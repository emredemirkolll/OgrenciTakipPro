namespace OgrenciTakip.Business.Services;

public sealed record CourseListItem(int Id, string Name, int TopicCount);
public sealed record TopicListItem(int Id, int CourseId, string CourseName, string Name)
{
    public override string ToString() => $"{CourseName} — {Name}";
}

public interface ICatalogService
{
    IReadOnlyList<CourseListItem> GetCourses();
    IReadOnlyList<TopicListItem> GetTopics(int? courseId = null);
    OperationResult AddCourse(UserSession session, string name);
    OperationResult UpdateCourse(UserSession session, int courseId, string newName);
    OperationResult DeleteCourse(UserSession session, int courseId);
    OperationResult AddTopic(UserSession session, int courseId, string name);
    OperationResult UpdateTopic(UserSession session, int topicId, string newName);
    OperationResult DeleteTopic(UserSession session, int topicId);
}
