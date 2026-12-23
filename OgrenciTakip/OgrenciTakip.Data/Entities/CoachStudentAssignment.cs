namespace OgrenciTakip.Data.Entities;

// Hangi koç hangi öğrenciyle ilgileniyor.
public class CoachStudentAssignment : BaseEntity
{
    public int CoachId { get; set; }
    public User Coach { get; set; } = null!;

    public int StudentProfileId { get; set; }
    public StudentProfile StudentProfile { get; set; } = null!;

    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
}
