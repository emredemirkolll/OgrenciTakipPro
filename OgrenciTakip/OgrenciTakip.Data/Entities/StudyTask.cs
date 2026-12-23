namespace OgrenciTakip.Data.Entities;

public class StudyTask : BaseEntity
{
    public int StudentProfileId { get; set; }
    public StudentProfile StudentProfile { get; set; } = null!;

    public int? AssignedByUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? CourseName { get; set; }
    public DateTime DueDate { get; set; }
    public int TargetMinutes { get; set; } = 30;
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
}
