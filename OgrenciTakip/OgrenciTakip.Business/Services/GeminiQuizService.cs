using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class GeminiQuizService : IAiQuizService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };
    private readonly AppDbContext _db;

    public GeminiQuizService(AppDbContext db)
    {
        _db = db;
    }

    public bool HasEnvironmentApiKey() => !string.IsNullOrWhiteSpace(GetApiKey(null));

    private static string? GetApiKey(string? overrideKey)
    {
        if (!string.IsNullOrWhiteSpace(overrideKey))
            return overrideKey.Trim();

        return Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.Process)
            ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.User)
            ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.Machine);
    }

    public async Task<(AiQuizDetail? Quiz, string Message)> GenerateQuizAsync(
        int userId, int topicId, string difficulty, int count, string? overrideApiKey = null)
    {
        var profile = _db.StudentProfiles.FirstOrDefault(s => s.UserId == userId);
        if (profile is null)
            return (null, "Öğrenci profili bulunamadı.");

        bool isMixedAllTopics = topicId <= 0;
        var allTopics = _db.Topics.Include(t => t.Course).ToList();
        if (allTopics.Count == 0)
            return (null, "Sistemde kayıtlı ders/konu bulunamadı.");

        var topic = isMixedAllTopics
            ? allTopics[Random.Shared.Next(allTopics.Count)]
            : allTopics.FirstOrDefault(t => t.Id == topicId);

        if (topic is null)
            return (null, "Seçilen konu bulunamadı.");

        if (count < 1 || count > 30)
            return (null, "Soru sayısı 1 ile 30 arasında olmalıdır.");

        string? apiKey = GetApiKey(overrideApiKey);
        if (string.IsNullOrWhiteSpace(apiKey))
            return (null, "GEMINI_API_KEY bulunamadı. Lütfen anahtarı girin veya ortam değişkenini kontrol edin.");

        string scopeInstruction = isMixedAllTopics
            ? $"Tüm ders ve konulardan ({string.Join(", ", allTopics.Select(t => $"{t.Course.Name}: {t.Name}").Take(18))}) dengeli dağılmış karışık bir deneme testi hazırla."
            : $"Ders: {topic.Course.Name}, Konu: {topic.Name}.";

        string prompt =
            $"Sen deneyimli bir Türk lise/üniversite öğretmenisin. " +
            $"{scopeInstruction} Zorluk seviyesi: {difficulty}. " +
            $"Tam {count} adet çoktan seçmeli (4 şıklı: A, B, C, D) özgün Türkçe soru üret. " +
            $"Her sorunun tek bir doğru cevabı ve kısa açıklaması olsun. Matematiksel ifadelerde asla ^ veya _ kullanma; üsleri ve sembolleri doğrudan Unicode olarak yaz (örneğin x² + 3x³, 2ⁿ, √x, π, ≤, ≥, ≠, ½ gibi). " +
            $"Yanıtı SADECE geçerli bir JSON dizisi olarak ver, başka hiçbir açıklama veya markdown bloğu ekleme. " +
            $"Şema: [{{\"questionText\":\"...\",\"optionA\":\"...\",\"optionB\":\"...\",\"optionC\":\"...\",\"optionD\":\"...\",\"correctOption\":\"A\",\"explanation\":\"...\"}}]";

        try
        {
            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    temperature = 0.7
                }
            };

            string url = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";
            using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
            request.Headers.Add("x-goog-api-key", apiKey);
            using var response = await Http.SendAsync(request);
            string body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return (null, $"Gemini API hatası ({(int)response.StatusCode}): {ExtractApiError(body)}");

            string rawJson = ExtractCandidateText(body);
            var generated = JsonSerializer.Deserialize<List<GeneratedQuestionItem>>(rawJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (generated is null || generated.Count == 0)
                return (null, "Yapay zekâ boş veya okunamayan bir yanıt döndürdü.");

            var quiz = new AiQuiz
            {
                StudentProfileId = profile.Id,
                TopicId = topic.Id,
                Difficulty = difficulty,
                QuestionCount = generated.Count,
                IsCompleted = false
            };

            int order = 1;
            foreach (var g in generated)
            {
                string correct = (g.CorrectOption ?? "A").Trim().ToUpperInvariant();
                if (correct is not ("A" or "B" or "C" or "D")) correct = "A";

                quiz.Questions.Add(new AiQuestion
                {
                    OrderNo = order++,
                    QuestionText = g.QuestionText?.Trim() ?? "Soru metni yok",
                    OptionA = g.OptionA?.Trim() ?? "-",
                    OptionB = g.OptionB?.Trim() ?? "-",
                    OptionC = g.OptionC?.Trim() ?? "-",
                    OptionD = g.OptionD?.Trim() ?? "-",
                    CorrectOption = correct,
                    Explanation = g.Explanation?.Trim()
                });
            }

            _db.AiQuizzes.Add(quiz);
            _db.SaveChanges();

            return (GetQuizDetail(userId, quiz.Id), $"{quiz.Questions.Count} adet soru üretildi.");
        }
        catch (TaskCanceledException)
        {
            return (null, "İstek zaman aşımına uğradı. İnternet bağlantınızı kontrol edip tekrar deneyin.");
        }
        catch (Exception ex)
        {
            return (null, "Soru üretilirken hata oluştu: " + ex.Message);
        }
    }

    public OperationResult SubmitAnswers(int userId, int quizId, Dictionary<int, string> answers)
    {
        var quiz = _db.AiQuizzes
            .Include(q => q.Questions)
            .FirstOrDefault(q => q.Id == quizId && q.StudentProfile.UserId == userId);

        if (quiz is null)
            return new OperationResult(false, "Test bulunamadı.");

        int correctCount = 0;
        foreach (var q in quiz.Questions)
        {
            answers.TryGetValue(q.Id, out string? ans);
            q.StudentAnswer = string.IsNullOrWhiteSpace(ans) ? null : ans.Trim().ToUpperInvariant();
            if (q.StudentAnswer == q.CorrectOption)
                correctCount++;
        }

        quiz.CorrectCount = correctCount;
        quiz.IsCompleted = true;
        _db.SaveChanges();

        return new OperationResult(true, $"Test tamamlandı! Doğru sayısı: {correctCount} / {quiz.QuestionCount}");
    }

    public IReadOnlyList<AiQuizSummary> GetHistory(int userId)
    {
        return _db.AiQuizzes
            .AsNoTracking()
            .Where(q => q.StudentProfile.UserId == userId)
            .OrderByDescending(q => q.CreatedAt)
            .Select(q => new AiQuizSummary(
                q.Id, q.CreatedAt.ToLocalTime(), q.Topic.Course.Name, q.Topic.Name,
                q.Difficulty, q.QuestionCount, q.CorrectCount, q.IsCompleted))
            .ToList();
    }

    public AiQuizDetail? GetQuizDetail(int userId, int quizId)
    {
        var quiz = _db.AiQuizzes
            .AsNoTracking()
            .Include(q => q.Topic).ThenInclude(t => t.Course)
            .Include(q => q.Questions)
            .FirstOrDefault(q => q.Id == quizId && q.StudentProfile.UserId == userId);

        if (quiz is null) return null;

        return new AiQuizDetail
        {
            QuizId = quiz.Id,
            CourseName = quiz.Topic.Course.Name,
            TopicName = quiz.Topic.Name,
            Difficulty = quiz.Difficulty,
            IsCompleted = quiz.IsCompleted,
            CorrectCount = quiz.CorrectCount,
            QuestionCount = quiz.QuestionCount,
            Questions = quiz.Questions
                .OrderBy(x => x.OrderNo)
                .Select(x => new AiQuestionDto
                {
                    Id = x.Id,
                    OrderNo = x.OrderNo,
                    QuestionText = MathTextFormatter.Format(x.QuestionText),
                    OptionA = MathTextFormatter.Format(x.OptionA),
                    OptionB = MathTextFormatter.Format(x.OptionB),
                    OptionC = MathTextFormatter.Format(x.OptionC),
                    OptionD = MathTextFormatter.Format(x.OptionD),
                    CorrectOption = x.CorrectOption,
                    Explanation = MathTextFormatter.Format(x.Explanation ?? string.Empty),
                    StudentAnswer = x.StudentAnswer
                })
                .ToList()
        };
    }

    private static string ExtractCandidateText(string body)
    {
        using var doc = JsonDocument.Parse(body);
        string text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString() ?? "[]";

        text = text.Trim();
        if (text.StartsWith("```"))
        {
            int firstNewLine = text.IndexOf('\n');
            if (firstNewLine >= 0) text = text[(firstNewLine + 1)..];
            if (text.EndsWith("```")) text = text[..^3];
        }
        return text.Trim();
    }

    private static string ExtractApiError(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("error").GetProperty("message").GetString() ?? body;
        }
        catch
        {
            return body.Length > 200 ? body[..200] : body;
        }
    }

    private sealed class GeneratedQuestionItem
    {
        [JsonPropertyName("questionText")] public string? QuestionText { get; set; }
        [JsonPropertyName("optionA")] public string? OptionA { get; set; }
        [JsonPropertyName("optionB")] public string? OptionB { get; set; }
        [JsonPropertyName("optionC")] public string? OptionC { get; set; }
        [JsonPropertyName("optionD")] public string? OptionD { get; set; }
        [JsonPropertyName("correctOption")] public string? CorrectOption { get; set; }
        [JsonPropertyName("explanation")] public string? Explanation { get; set; }
    }
}


