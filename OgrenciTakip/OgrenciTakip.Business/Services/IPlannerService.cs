namespace OgrenciTakip.Business.Services;

public sealed class TaskItem
{
    public int Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public int TargetMinutes { get; set; }
    public bool IsCompleted { get; set; }
    public string Source { get; set; } = string.Empty;
}

public sealed record CourseProgressCard(
    int CourseId,
    string CourseName,
    int TotalTopics,
    int CompletedTopics,
    int Percentage);

public sealed record TopicProgressItem(
    int TopicId,
    string CourseName,
    string TopicName,
    bool IsCompleted);

public sealed record MistakeItem(
    int QuestionId,
    DateTime QuizDate,
    string CourseName,
    string TopicName,
    string QuestionText,
    string StudentAnswer,
    string CorrectOption,
    string Explanation);

public sealed record CoachingNoteItem(
    int Id,
    DateTime MeetingDate,
    string CoachName,
    string StudentName,
    string Summary,
    string NextGoal);

public sealed record AnnouncementItem(
    int Id,
    DateTime CreatedAt,
    string AuthorName,
    string Title,
    string Content);

public interface IPlannerService
{
    IReadOnlyList<TaskItem> GetTasks(UserSession session, int? studentProfileId = null);
    OperationResult AddTask(UserSession session, int? targetStudentProfileId, string title, string? courseName, DateTime dueDate, int targetMinutes);
    OperationResult ToggleTask(UserSession session, int taskId, bool isCompleted);
    OperationResult DeleteTask(UserSession session, int taskId);

    IReadOnlyList<CourseProgressCard> GetCourseCards(int userId);
    IReadOnlyList<TopicProgressItem> GetTopicChecklist(int userId, int? courseId = null);
    OperationResult SetTopicCompleted(int userId, int topicId, bool completed);

    IReadOnlyList<MistakeItem> GetMistakes(int userId);
    OperationResult MarkMistakeReviewed(int userId, int questionId);
    MistakeDetail? GetMistakeDetail(int userId, int questionId);

    IReadOnlyList<CoachingNoteItem> GetCoachingNotes(UserSession session);
    OperationResult AddCoachingNote(UserSession session, int studentProfileId, DateTime date, string summary, string? nextGoal);

    IReadOnlyList<AnnouncementItem> GetAnnouncements();
    OperationResult AddAnnouncement(UserSession session, string title, string content);

    OperationResult UpdateFullName(int userId, string newFullName);
}
