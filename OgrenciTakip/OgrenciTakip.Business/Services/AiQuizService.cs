using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace OgrenciTakip.Business.Services
{
    public class GenerateQuizRequest
    {
        public int UserId { get; set; }
        public string ExamType { get; set; } = "YKS";
        public string Subject { get; set; } = "Matematik";
        public string Topic { get; set; } = "Türev";
        public string Difficulty { get; set; } = "Orta";
        public int QuestionCount { get; set; } = 3;
    }

    internal class GeminiQuestionDto
    {
        [JsonPropertyName("questionText")]
        public string QuestionText { get; set; } = string.Empty;

        [JsonPropertyName("optionA")]
        public string OptionA { get; set; } = string.Empty;

        [JsonPropertyName("optionB")]
        public string OptionB { get; set; } = string.Empty;

        [JsonPropertyName("optionC")]
        public string OptionC { get; set; } = string.Empty;

        [JsonPropertyName("optionD")]
        public string OptionD { get; set; } = string.Empty;

        [JsonPropertyName("optionE")]
        public string OptionE { get; set; } = string.Empty;

        [JsonPropertyName("correctOption")]
        public string CorrectOption { get; set; } = "A";

        [JsonPropertyName("explanation")]
        public string Explanation { get; set; } = string.Empty;
    }

    public class AiQuizService
    {
        private readonly AppDbContext _db;
        private readonly string _apiKey;
        private static readonly HttpClient _httpClient = new();

        public AiQuizService(AppDbContext db, string apiKey)
        {
            _db = db;
            _apiKey = apiKey?.Trim() ?? string.Empty;
        }

        public async Task<AiQuizSet> GenerateAndSaveQuizAsync(GenerateQuizRequest req)
        {
            List<GeminiQuestionDto> generatedItems;

            if (!string.IsNullOrWhiteSpace(_apiKey) && !_apiKey.Contains("BURAYA_API_ANAHTARI"))
            {
                generatedItems = await CallGeminiApiAsync(req);
            }
            else
            {
                generatedItems = BuildFallbackDemoQuestions(req);
            }

            var quizSet = new AiQuizSet
            {
                CreatedByUserId = req.UserId,
                ExamType = req.ExamType,
                Subject = req.Subject,
                Topic = req.Topic,
                Difficulty = req.Difficulty,
                CreatedAt = DateTime.UtcNow
            };

            int order = 1;
            foreach (var item in generatedItems)
            {
                quizSet.Questions.Add(new AiQuestionItem
                {
                    QuestionOrder = order++,
                    QuestionText = item.QuestionText,
                    OptionA = item.OptionA,
                    OptionB = item.OptionB,
                    OptionC = item.OptionC,
                    OptionD = item.OptionD,
                    OptionE = item.OptionE,
                    CorrectOption = item.CorrectOption.Trim().ToUpperInvariant(),
                    Explanation = item.Explanation
                });
            }

            _db.AiQuizSets.Add(quizSet);
            await _db.SaveChangesAsync();
            return quizSet;
        }

        private async Task<List<GeminiQuestionDto>> CallGeminiApiAsync(GenerateQuizRequest req)
        {
            string cleanKey = Uri.EscapeDataString(_apiKey.Trim());
            string[] candidateModels =
            {
                "gemini-3.5-flash",
                "gemini-3-flash-preview",
                "gemini-2.5-flash",
                "gemini-2.0-flash"
            };

            string prompt = $@"Sen Türkiye'deki {req.ExamType} sınav sistemine hakim uzman bir öğretmensin.
Ders: {req.Subject}
Konu: {req.Topic}
Zorluk: {req.Difficulty}
Soru Sayısı: {req.QuestionCount}

Kurallar:
- Tam olarak {req.QuestionCount} adet 5 şıklı (A, B, C, D, E) özgün çoktan seçmeli soru üret.
- Yanıtı YALNIZCA geçerli bir JSON dizisi olarak döndür, markdown kod bloğu (```json) kullanma.
- Şema: [{{""questionText"":""..."",""optionA"":""..."",""optionB"":""..."",""optionC"":""..."",""optionD"":""..."",""optionE"":""..."",""correctOption"":""A"",""explanation"":""...""}}]";

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json"
                }
            };

            string jsonPayload = JsonSerializer.Serialize(payload);
            string lastError = "Uygun model bulunamadı.";

            foreach (var model in candidateModels)
            {
                var uriBuilder = new UriBuilder
                {
                    Scheme = "https",
                    Host = "generativelanguage.googleapis.com",
                    Path = $"/v1beta/models/{model}:generateContent",
                    Query = $"key={cleanKey}"
                };

                using var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(uriBuilder.Uri, content);
                string responseBody = await response.Content.ReadAsStringAsync();

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    lastError = $"{model} bulunamadı.";
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                    throw new Exception($"Gemini API hatası ({response.StatusCode}): {responseBody}");

                using var doc = JsonDocument.Parse(responseBody);
                string rawJson = doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString() ?? "[]";

                rawJson = rawJson.Replace("```json", "").Replace("```", "").Trim();
                var questions = JsonSerializer.Deserialize<List<GeminiQuestionDto>>(rawJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (questions == null || questions.Count == 0)
                    throw new Exception("Model geçerli soru listesi döndürmedi.");

                return questions;
            }

            throw new Exception($"Hiçbir Gemini modeli yanıt vermedi ({lastError}).");
        }

        private static List<GeminiQuestionDto> BuildFallbackDemoQuestions(GenerateQuizRequest req)
        {
            var list = new List<GeminiQuestionDto>();
            for (int i = 1; i <= req.QuestionCount; i++)
            {
                list.Add(new GeminiQuestionDto
                {
                    QuestionText = $"[{req.ExamType} - {req.Subject} / {req.Topic} - {req.Difficulty}] Örnek Soru {i}: {req.Topic} konusunun temel kazanımlarını ölçen bu soruda doğru öncül aşağıdakilerden hangisidir?",
                    OptionA = "Yalnız I",
                    OptionB = "Yalnız II",
                    OptionC = "I ve II",
                    OptionD = "II ve III",
                    OptionE = "I, II ve III",
                    CorrectOption = i % 2 == 1 ? "C" : "D",
                    Explanation = $"Demo Modu Çözümü: {req.Topic} kazanımına göre ilgili öncüller birlikte değerlendirildiğinde doğru seçenek {(i % 2 == 1 ? "C" : "D")} şıkkıdır."
                });
            }
            return list;
        }

        public async Task<int> SubmitQuizAnswersAsync(int quizSetId, Dictionary<int, string> selectedAnswers)
        {
            var quiz = await _db.AiQuizSets
                .Include(q => q.Questions)
                .FirstOrDefaultAsync(q => q.Id == quizSetId);

            if (quiz == null || quiz.Questions.Count == 0) return 0;

            int correctCount = 0;
            foreach (var q in quiz.Questions)
            {
                if (selectedAnswers.TryGetValue(q.Id, out var chosen))
                {
                    q.StudentSelectedOption = chosen;
                    if (string.Equals(chosen, q.CorrectOption, StringComparison.OrdinalIgnoreCase))
                        correctCount++;
                }
            }

            int score = (int)Math.Round((double)correctCount / quiz.Questions.Count * 100);
            quiz.ScorePercent = score;
            await _db.SaveChangesAsync();
            return score;
        }

        public async Task<List<AiQuizSet>> GetUserQuizHistoryAsync(int userId)
        {
            return await _db.AiQuizSets
                .Include(q => q.Questions)
                .Where(q => q.CreatedByUserId == userId)
                .OrderByDescending(q => q.CreatedAt)
                .Take(15)
                .ToListAsync();
        }
    }
}