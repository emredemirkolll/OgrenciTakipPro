namespace OgrenciTakip.Data.Entities;

public class AiQuestion : BaseEntity
{
    public int AiQuizId { get; set; }
    public AiQuiz AiQuiz { get; set; } = null!;

    public int OrderNo { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string OptionA { get; set; } = string.Empty;
    public string OptionB { get; set; } = string.Empty;
    public string OptionC { get; set; } = string.Empty;
    public string OptionD { get; set; } = string.Empty;
    public string CorrectOption { get; set; } = "A";
    public string? Explanation { get; set; }
    public string? StudentAnswer { get; set; }
    public bool IsReviewed { get; set; }
}
