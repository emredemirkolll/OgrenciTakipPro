namespace OgrenciTakip.Data.Entities;

public class AiQuiz : BaseEntity
{
    public int StudentProfileId { get; set; }
    public StudentProfile StudentProfile { get; set; } = null!;

    public int TopicId { get; set; }
    public Topic Topic { get; set; } = null!;

    public string Difficulty { get; set; } = "Orta";
    public int QuestionCount { get; set; }
    public int CorrectCount { get; set; }
    public bool IsCompleted { get; set; }

    public ICollection<AiQuestion> Questions { get; set; } = new List<AiQuestion>();
}
