namespace OgrenciTakip.Data.Entities;

public class StudentProfile : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string StudentNumber { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public ICollection<CoachStudentAssignment> Assignments { get; set; } = new List<CoachStudentAssignment>();
}
