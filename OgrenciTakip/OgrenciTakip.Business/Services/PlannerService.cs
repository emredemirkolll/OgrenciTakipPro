using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class PlannerService : IPlannerService
{
    private readonly AppDbContext _db;

    public PlannerService(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<TaskItem> GetTasks(UserSession session, int? studentProfileId = null)
    {
        var query = _db.StudyTasks
            .AsNoTracking()
            .Include(t => t.StudentProfile).ThenInclude(s => s.User)
            .AsQueryable();

        if (session.IsStudent)
            query = query.Where(t => t.StudentProfile.UserId == session.Id);
        else if (session.IsCoach)
            query = query.Where(t => t.StudentProfile.Assignments.Any(a => a.CoachId == session.Id));

        if (studentProfileId.HasValue)
            query = query.Where(t => t.StudentProfileId == studentProfileId.Value);

        return query
            .OrderBy(t => t.IsCompleted)
            .ThenBy(t => t.DueDate)
            .Select(t => new TaskItem
            {
                Id = t.Id,
                StudentName = t.StudentProfile.User.FullName,
                Title = t.Title,
                CourseName = string.IsNullOrWhiteSpace(t.CourseName) ? "Genel" : t.CourseName,
                DueDate = t.DueDate,
                TargetMinutes = t.TargetMinutes,
                IsCompleted = t.IsCompleted,
                Source = t.AssignedByUserId.HasValue ? "Koç / Yönetici Ataması" : "Kişisel Hedef"
            })
            .ToList();
    }

    public OperationResult AddTask(UserSession session, int? targetStudentProfileId, string title, string? courseName, DateTime dueDate, int targetMinutes)
    {
        title = (title ?? string.Empty).Trim();
        if (title.Length == 0)
            return new OperationResult(false, "Görev başlığı boş olamaz.");
        if (targetMinutes < 5 || targetMinutes > 600)
            return new OperationResult(false, "Hedef süre 5 ile 600 dakika arasında olmalı.");

        int profileId;
        int? assignedBy = null;

        if (session.IsStudent)
        {
            var p = _db.StudentProfiles.FirstOrDefault(s => s.UserId == session.Id);
            if (p is null) return new OperationResult(false, "Öğrenci profili bulunamadı.");
            profileId = p.Id;
        }
        else
        {
            if (!targetStudentProfileId.HasValue)
                return new OperationResult(false, "Görev atanacak öğrenciyi seçin.");
            if (session.IsCoach && !_db.CoachStudentAssignments.Any(a => a.CoachId == session.Id && a.StudentProfileId == targetStudentProfileId.Value))
                throw new UnauthorizedAccessException("Bu öğrenci size atanmış değil.");

            profileId = targetStudentProfileId.Value;
            assignedBy = session.Id;
        }

        _db.StudyTasks.Add(new StudyTask
        {
            StudentProfileId = profileId,
            AssignedByUserId = assignedBy,
            Title = title,
            CourseName = string.IsNullOrWhiteSpace(courseName) ? "Genel" : courseName.Trim(),
            DueDate = dueDate.Date,
            TargetMinutes = targetMinutes,
            IsCompleted = false
        });
        _db.SaveChanges();
        return new OperationResult(true, "Görev programa eklendi.");
    }

    public OperationResult ToggleTask(UserSession session, int taskId, bool isCompleted)
    {
        var task = _db.StudyTasks.Include(t => t.StudentProfile).FirstOrDefault(t => t.Id == taskId);
        if (task is null) return new OperationResult(false, "Görev bulunamadı.");

        if (session.IsStudent && task.StudentProfile.UserId != session.Id)
            throw new UnauthorizedAccessException("Yalnızca kendi görevinizi güncelleyebilirsiniz.");

        task.IsCompleted = isCompleted;
        task.CompletedAt = isCompleted ? DateTime.UtcNow : null;
        _db.SaveChanges();
        return new OperationResult(true, "Görev durumu güncellendi.");
    }

    public OperationResult DeleteTask(UserSession session, int taskId)
    {
        var task = _db.StudyTasks
            .Include(t => t.StudentProfile)
            .ThenInclude(s => s.Assignments)
            .FirstOrDefault(t => t.Id == taskId);
        if (task is null) return new OperationResult(false, "Görev bulunamadı.");

        if (session.IsStudent && task.StudentProfile.UserId != session.Id)
            throw new UnauthorizedAccessException("Yalnızca kendi görevinizi silebilirsiniz.");

        if (session.IsCoach && !task.StudentProfile.Assignments.Any(a => a.CoachId == session.Id))
            throw new UnauthorizedAccessException("Yalnızca size atanmış öğrencilerin görevlerini silebilirsiniz.");

        _db.StudyTasks.Remove(task);
        _db.SaveChanges();
        return new OperationResult(true, "Görev silindi.");
    }

    public IReadOnlyList<CourseProgressCard> GetCourseCards(int userId)
    {
        var profile = _db.StudentProfiles.FirstOrDefault(s => s.UserId == userId);
        var completedIds = profile is null
            ? new HashSet<int>()
            : _db.TopicProgresses
                .Where(p => p.StudentProfileId == profile.Id && p.IsCompleted)
                .Select(p => p.TopicId)
                .ToHashSet();

        return _db.Courses
            .AsNoTracking()
            .Include(c => c.Topics)
            .OrderBy(c => c.Name)
            .ToList()
            .Select(c =>
            {
                int total = c.Topics.Count;
                int done = c.Topics.Count(t => completedIds.Contains(t.Id));
                int pct = total == 0 ? 0 : (int)Math.Round(100.0 * done / total);
                return new CourseProgressCard(c.Id, c.Name, total, done, pct);
            })
            .ToList();
    }

    public IReadOnlyList<TopicProgressItem> GetTopicChecklist(int userId, int? courseId = null)
    {
        var profile = _db.StudentProfiles.FirstOrDefault(s => s.UserId == userId);
        var completedIds = profile is null
            ? new HashSet<int>()
            : _db.TopicProgresses
                .Where(p => p.StudentProfileId == profile.Id && p.IsCompleted)
                .Select(p => p.TopicId)
                .ToHashSet();

        var query = _db.Topics.AsNoTracking().Include(t => t.Course).AsQueryable();
        if (courseId.HasValue)
            query = query.Where(t => t.CourseId == courseId.Value);

        return query
            .OrderBy(t => t.Course.Name)
            .ThenBy(t => t.Name)
            .ToList()
            .Select(t => new TopicProgressItem(t.Id, t.Course.Name, t.Name, completedIds.Contains(t.Id)))
            .ToList();
    }

    public OperationResult SetTopicCompleted(int userId, int topicId, bool completed)
    {
        var profile = _db.StudentProfiles.FirstOrDefault(s => s.UserId == userId);
        if (profile is null) return new OperationResult(false, "Öğrenci profili bulunamadı.");

        var row = _db.TopicProgresses.FirstOrDefault(p => p.StudentProfileId == profile.Id && p.TopicId == topicId);
        if (row is null)
        {
            _db.TopicProgresses.Add(new TopicProgress
            {
                StudentProfileId = profile.Id,
                TopicId = topicId,
                IsCompleted = completed,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            row.IsCompleted = completed;
            row.UpdatedAt = DateTime.UtcNow;
        }

        _db.SaveChanges();
        return new OperationResult(true, "Konu ilerlemesi güncellendi.");
    }

    public IReadOnlyList<MistakeItem> GetMistakes(int userId)
    {
        return _db.AiQuestions
            .AsNoTracking()
            .Include(q => q.AiQuiz).ThenInclude(z => z.Topic).ThenInclude(t => t.Course)
            .Where(q => q.AiQuiz.StudentProfile.UserId == userId
                     && q.AiQuiz.IsCompleted
                     && !q.IsReviewed && q.StudentAnswer != q.CorrectOption)
            .OrderByDescending(q => q.AiQuiz.CreatedAt)
            .ToList()
            .Select(q => new MistakeItem(
                q.Id,
                q.AiQuiz.CreatedAt.ToLocalTime(),
                q.AiQuiz.Topic.Course.Name,
                q.AiQuiz.Topic.Name,
                MathTextFormatter.Format(q.QuestionText),
                string.IsNullOrWhiteSpace(q.StudentAnswer) ? "Boş" : q.StudentAnswer,
                q.CorrectOption,
                MathTextFormatter.Format(q.Explanation ?? string.Empty)))
            .ToList();
    }

    public MistakeDetail? GetMistakeDetail(int userId, int questionId)
    {
        var q = _db.AiQuestions
            .AsNoTracking()
            .Include(x => x.AiQuiz).ThenInclude(z => z.Topic).ThenInclude(t => t.Course)
            .FirstOrDefault(x => x.Id == questionId && x.AiQuiz.StudentProfile.UserId == userId);

        if (q is null) return null;

        return new MistakeDetail(
            q.Id,
            q.AiQuiz.Topic.Course.Name,
            q.AiQuiz.Topic.Name,
            MathTextFormatter.Format(q.QuestionText),
            MathTextFormatter.Format(q.OptionA),
            MathTextFormatter.Format(q.OptionB),
            MathTextFormatter.Format(q.OptionC),
            MathTextFormatter.Format(q.OptionD),
            string.IsNullOrWhiteSpace(q.StudentAnswer) ? "Boş" : q.StudentAnswer,
            q.CorrectOption,
            MathTextFormatter.Format(q.Explanation ?? string.Empty));
    }

    public OperationResult MarkMistakeReviewed(int userId, int questionId)
    {
        var q = _db.AiQuestions
            .Include(x => x.AiQuiz).ThenInclude(z => z.StudentProfile)
            .FirstOrDefault(x => x.Id == questionId && x.AiQuiz.StudentProfile.UserId == userId);

        if (q is null) return new OperationResult(false, "Soru bulunamadı.");

        q.IsReviewed = true;
        _db.SaveChanges();
        return new OperationResult(true, "Soru tekrar edildi olarak işaretlendi ve hata defterinden çıkarıldı.");
    }

    public IReadOnlyList<CoachingNoteItem> GetCoachingNotes(UserSession session)
    {
        var query = _db.CoachingNotes
            .AsNoTracking()
            .Include(c => c.Coach)
            .Include(c => c.StudentProfile).ThenInclude(s => s.User)
            .AsQueryable();

        if (session.IsStudent)
            query = query.Where(c => c.StudentProfile.UserId == session.Id);
        else if (session.IsCoach)
            query = query.Where(c => c.CoachId == session.Id);

        return query
            .OrderByDescending(c => c.MeetingDate)
            .Select(c => new CoachingNoteItem(
                c.Id,
                c.MeetingDate,
                c.Coach.FullName,
                c.StudentProfile.User.FullName,
                c.Summary,
                c.NextGoal ?? "-"))
            .ToList();
    }

    public OperationResult AddCoachingNote(UserSession session, int studentProfileId, DateTime date, string summary, string? nextGoal)
    {
        Access.RequireStaff(session);

        summary = (summary ?? string.Empty).Trim();
        if (summary.Length == 0)
            return new OperationResult(false, "Görüşme özeti boş olamaz.");

        if (session.IsCoach && !_db.CoachStudentAssignments.Any(a => a.CoachId == session.Id && a.StudentProfileId == studentProfileId))
            throw new UnauthorizedAccessException("Bu öğrenci size atanmış değil.");

        _db.CoachingNotes.Add(new CoachingNote
        {
            CoachId = session.Id,
            StudentProfileId = studentProfileId,
            MeetingDate = date.Date,
            Summary = summary,
            NextGoal = string.IsNullOrWhiteSpace(nextGoal) ? null : nextGoal.Trim()
        });
        _db.SaveChanges();
        return new OperationResult(true, "Koçluk görüşme notu kaydedildi.");
    }

    public IReadOnlyList<AnnouncementItem> GetAnnouncements()
    {
        return _db.Announcements
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new AnnouncementItem(a.Id, a.CreatedAt.ToLocalTime(), a.AuthorName, a.Title, a.Content))
            .ToList();
    }

    public OperationResult AddAnnouncement(UserSession session, string title, string content)
    {
        Access.RequireStaff(session);

        title = (title ?? string.Empty).Trim();
        content = (content ?? string.Empty).Trim();
        if (title.Length == 0 || content.Length == 0)
            return new OperationResult(false, "Duyuru başlığı ve içeriği zorunludur.");

        _db.Announcements.Add(new Announcement
        {
            AuthorName = $"{session.FullName} ({session.RoleName})",
            Title = title,
            Content = content
        });
        _db.SaveChanges();
        return new OperationResult(true, "Duyuru yayınlandı.");
    }

    public OperationResult UpdateFullName(int userId, string newFullName)
    {
        var user = _db.Users.Find(userId);
        if (user is null) return new OperationResult(false, "Kullanıcı bulunamadı.");
        if (user.Role != UserRole.Admin)
            return new OperationResult(false, "Ad Soyad değişikliği yalnızca Sistem Yöneticisi tarafından yapılabilir.");

        newFullName = (newFullName ?? string.Empty).Trim();
        if (newFullName.Length < 3)
            return new OperationResult(false, "Ad soyad en az 3 karakter olmalıdır.");

        user.FullName = newFullName;
        _db.SaveChanges();
        return new OperationResult(true, "Ad soyad güncellendi (bir sonraki girişte üst başlıkta görünür).");
    }
}
