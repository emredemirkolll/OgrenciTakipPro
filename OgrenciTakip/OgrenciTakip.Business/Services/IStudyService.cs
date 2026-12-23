namespace OgrenciTakip.Business.Services;

public sealed record StudyLogItem(
    int Id,
    DateTime StudyDate,
    string Course,
    string Topic,
    int Minutes,
    int QuestionsSolved,
    string Note);

public interface IStudyService
{
    IReadOnlyList<StudyLogItem> GetMyLogs(int userId);
    OperationResult AddLog(int userId, int topicId, DateTime date, int minutes, int questions, string? note);
    OperationResult UpdateLog(int userId, int logId, int minutes, int questions, string? note);
    OperationResult DeleteLog(int userId, int logId);
}
