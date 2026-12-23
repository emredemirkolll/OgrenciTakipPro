using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class CatalogService : ICatalogService
{
    private readonly AppDbContext _db;

    public CatalogService(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<CourseListItem> GetCourses()
    {
        return _db.Courses
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CourseListItem(c.Id, c.Name, c.Topics.Count))
            .ToList();
    }

    public IReadOnlyList<TopicListItem> GetTopics(int? courseId = null)
    {
        var query = _db.Topics.AsNoTracking().Include(t => t.Course).AsQueryable();
        if (courseId.HasValue)
            query = query.Where(t => t.CourseId == courseId.Value);

        return query
            .OrderBy(t => t.Course.Name)
            .ThenBy(t => t.Name)
            .Select(t => new TopicListItem(t.Id, t.CourseId, t.Course.Name, t.Name))
            .ToList();
    }

    public OperationResult AddCourse(UserSession session, string name)
    {
        Access.RequireStaff(session);
        name = (name ?? string.Empty).Trim();
        if (name.Length < 2)
            return new OperationResult(false, "Ders adı en az 2 karakter olmalıdır.");
        if (_db.Courses.Any(c => c.Name.ToLower() == name.ToLower()))
            return new OperationResult(false, "Bu isimde bir ders zaten var.");

        _db.Courses.Add(new Course { Name = name });
        _db.SaveChanges();
        return new OperationResult(true, "Ders eklendi.");
    }

    public OperationResult UpdateCourse(UserSession session, int courseId, string newName)
    {
        Access.RequireStaff(session);
        newName = (newName ?? string.Empty).Trim();
        if (newName.Length < 2)
            return new OperationResult(false, "Ders adı en az 2 karakter olmalıdır.");

        var course = _db.Courses.FirstOrDefault(c => c.Id == courseId);
        if (course is null)
            return new OperationResult(false, "Ders bulunamadı.");
        if (_db.Courses.Any(c => c.Id != courseId && c.Name.ToLower() == newName.ToLower()))
            return new OperationResult(false, "Bu isimde başka bir ders zaten var.");

        course.Name = newName;
        _db.SaveChanges();
        return new OperationResult(true, "Ders güncellendi.");
    }

    public OperationResult DeleteCourse(UserSession session, int courseId)
    {
        Access.RequireAdmin(session);
        var course = _db.Courses.Include(c => c.Topics).FirstOrDefault(c => c.Id == courseId);
        if (course is null)
            return new OperationResult(false, "Ders bulunamadı.");

        var topicIds = course.Topics.Select(t => t.Id).ToList();
        bool hasRecords = _db.StudyLogs.Any(l => topicIds.Contains(l.TopicId))
                          || _db.AiQuizzes.Any(q => topicIds.Contains(q.TopicId));
        if (hasRecords)
            return new OperationResult(false, "Bu derse ait çalışma kaydı veya AI testi olduğu için silinemez.");

        _db.Topics.RemoveRange(course.Topics);
        _db.Courses.Remove(course);
        _db.SaveChanges();
        return new OperationResult(true, "Ders ve konuları silindi.");
    }

    public OperationResult AddTopic(UserSession session, int courseId, string name)
    {
        Access.RequireStaff(session);
        name = (name ?? string.Empty).Trim();
        if (name.Length < 2)
            return new OperationResult(false, "Konu adı en az 2 karakter olmalıdır.");
        if (!_db.Courses.Any(c => c.Id == courseId))
            return new OperationResult(false, "Seçili ders bulunamadı.");
        if (_db.Topics.Any(t => t.CourseId == courseId && t.Name.ToLower() == name.ToLower()))
            return new OperationResult(false, "Bu derste aynı isimde konu zaten var.");

        _db.Topics.Add(new Topic { CourseId = courseId, Name = name });
        _db.SaveChanges();
        return new OperationResult(true, "Konu eklendi.");
    }

    public OperationResult UpdateTopic(UserSession session, int topicId, string newName)
    {
        Access.RequireStaff(session);
        newName = (newName ?? string.Empty).Trim();
        if (newName.Length < 2)
            return new OperationResult(false, "Konu adı en az 2 karakter olmalıdır.");

        var topic = _db.Topics.FirstOrDefault(t => t.Id == topicId);
        if (topic is null)
            return new OperationResult(false, "Konu bulunamadı.");
        if (_db.Topics.Any(t => t.CourseId == topic.CourseId && t.Id != topicId && t.Name.ToLower() == newName.ToLower()))
            return new OperationResult(false, "Bu derste aynı isimde başka bir konu var.");

        topic.Name = newName;
        _db.SaveChanges();
        return new OperationResult(true, "Konu güncellendi.");
    }

    public OperationResult DeleteTopic(UserSession session, int topicId)
    {
        Access.RequireStaff(session);
        var topic = _db.Topics.FirstOrDefault(t => t.Id == topicId);
        if (topic is null)
            return new OperationResult(false, "Konu bulunamadı.");

        bool hasRecords = _db.StudyLogs.Any(l => l.TopicId == topicId)
                          || _db.AiQuizzes.Any(q => q.TopicId == topicId);
        if (hasRecords)
            return new OperationResult(false, "Bu konuya ait çalışma kaydı veya AI testi bulunduğu için silinemez.");

        _db.Topics.Remove(topic);
        _db.SaveChanges();
        return new OperationResult(true, "Konu silindi.");
    }
}
