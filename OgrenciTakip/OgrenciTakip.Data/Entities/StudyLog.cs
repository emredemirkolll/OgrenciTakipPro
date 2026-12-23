namespace OgrenciTakip.Data.Entities;

// Bir öğrencinin bir konuda yaptığı çalışma.
public class StudyLog : BaseEntity
{
    public int StudentProfileId { get; set; }
    public StudentProfile StudentProfile { get; set; } = null!;

    public int TopicId { get; set; }
    public Topic Topic { get; set; } = null!;

    public DateTime StudyDate { get; set; }
    public int Minutes { get; set; }
    public int QuestionsSolved { get; set; }
    public string? Note { get; set; }
}
