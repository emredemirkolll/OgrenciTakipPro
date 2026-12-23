namespace OgrenciTakip.Data.Entities;

public class CoachingNote : BaseEntity
{
    public int CoachId { get; set; }
    public User Coach { get; set; } = null!;

    public int StudentProfileId { get; set; }
    public StudentProfile StudentProfile { get; set; } = null!;

    public DateTime MeetingDate { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? NextGoal { get; set; }
}
