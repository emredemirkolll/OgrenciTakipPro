namespace OgrenciTakip.Business.Services;

public sealed class AiQuestionDto
{
    public int Id { get; set; }
    public int OrderNo { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string OptionA { get; set; } = string.Empty;
    public string OptionB { get; set; } = string.Empty;
    public string OptionC { get; set; } = string.Empty;
    public string OptionD { get; set; } = string.Empty;
    public string CorrectOption { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string? StudentAnswer { get; set; }
}

public sealed class AiQuizDetail
{
    public int QuizId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public string TopicName { get; set; } = string.Empty;
    public string Difficulty { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int CorrectCount { get; set; }
    public int QuestionCount { get; set; }
    public List<AiQuestionDto> Questions { get; set; } = new();
}

public sealed record AiQuizSummary(
    int QuizId,
    DateTime CreatedAt,
    string CourseName,
    string TopicName,
    string Difficulty,
    int QuestionCount,
    int CorrectCount,
    bool IsCompleted);

public interface IAiQuizService
{
    bool HasEnvironmentApiKey();
    Task<(AiQuizDetail? Quiz, string Message)> GenerateQuizAsync(
        int userId, int topicId, string difficulty, int count, string? overrideApiKey = null);
    OperationResult SubmitAnswers(int userId, int quizId, Dictionary<int, string> answers);
    IReadOnlyList<AiQuizSummary> GetHistory(int userId);
    AiQuizDetail? GetQuizDetail(int userId, int quizId);
}
