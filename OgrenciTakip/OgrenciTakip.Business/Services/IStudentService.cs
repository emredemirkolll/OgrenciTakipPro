namespace OgrenciTakip.Business.Services;

public sealed class StudentListItem
{
    public int StudentProfileId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public string Coaches { get; set; } = string.Empty;
    public int TotalMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public DateTime? LastStudyDate { get; set; }
    public bool IsActive { get; set; }
}

public sealed class CoachListItem
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int StudentCount { get; set; }
    public string Students { get; set; } = string.Empty;

    // Açılır listede "Ad Soyad (e-posta)" şeklinde görünsün.
    public override string ToString() => $"{FullName} ({Email})";
}

public interface IStudentService
{
    IReadOnlyList<StudentListItem> GetStudents(UserSession session);
    IReadOnlyList<CoachListItem> GetCoaches(UserSession session, bool onlyActive = false, int? assignedToStudentProfileId = null);
    IReadOnlyList<StudyLogItem> GetStudentLogs(UserSession session, int studentProfileId);
    OperationResult AssignCoach(UserSession session, int studentProfileId, int coachUserId);
    OperationResult UnassignCoach(UserSession session, int studentProfileId, int coachUserId);
}
