namespace OgrenciTakip.Business.Services;

public sealed record ExamResultItem(
    int Id,
    string StudentName,
    string StudentNumber,
    DateTime ExamDate,
    string ExamName,
    string ExamType,
    string Field,
    int TotalQuestions,
    int CorrectCount,
    int WrongCount,
    int BlankCount,
    double NetScore);

public interface IExamService
{
    IReadOnlyList<ExamResultItem> GetResults(UserSession session);
    OperationResult AddResult(UserSession session, string examName, string examType, string? field, DateTime date, int totalQuestions, int correct, int wrong);
    OperationResult DeleteResult(UserSession session, int resultId);
}
