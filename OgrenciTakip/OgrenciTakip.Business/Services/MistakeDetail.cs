namespace OgrenciTakip.Business.Services;

public sealed record MistakeDetail(
    int QuestionId,
    string CourseName,
    string TopicName,
    string QuestionText,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD,
    string StudentAnswer,
    string CorrectOption,
    string Explanation);
