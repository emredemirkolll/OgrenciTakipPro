using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class StudentService : IStudentService
{
    private readonly AppDbContext _db;

    public StudentService(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<StudentListItem> GetStudents(UserSession session)
    {
        Access.RequireStaff(session);

        var query = _db.StudentProfiles
            .AsNoTracking()
            .Include(s => s.User)
            .Include(s => s.Assignments).ThenInclude(a => a.Coach)
            .AsQueryable();

        // Koç yalnızca kendisine atanmış öğrencileri görür.
        if (session.IsCoach)
            query = query.Where(s => s.Assignments.Any(a => a.CoachId == session.Id));

        var profiles = query.OrderBy(s => s.User.FullName).ToList();
        var ids = profiles.Select(p => p.Id).ToList();

        var logGroups = _db.StudyLogs
            .Where(l => ids.Contains(l.StudentProfileId))
            .Select(l => new { l.StudentProfileId, l.Minutes, l.QuestionsSolved, l.StudyDate })
            .ToList()
            .GroupBy(l => l.StudentProfileId)
            .ToDictionary(g => g.Key, g => g);

        return profiles
            .Select(p =>
            {
                logGroups.TryGetValue(p.Id, out var group);
                return new StudentListItem
                {
                    StudentProfileId = p.Id,
                    FullName = p.User.FullName,
                    Email = p.User.Email,
                    StudentNumber = p.StudentNumber,
                    Coaches = string.Join(", ", p.Assignments.Select(a => a.Coach.FullName).OrderBy(n => n)),
                    TotalMinutes = group?.Sum(x => x.Minutes) ?? 0,
                    TotalQuestions = group?.Sum(x => x.QuestionsSolved) ?? 0,
                    LastStudyDate = group is null ? (DateTime?)null : group.Max(x => x.StudyDate),
                    IsActive = p.User.IsActive
                };
            })
            .ToList();
    }

    public IReadOnlyList<CoachListItem> GetCoaches(UserSession session, bool onlyActive = false, int? assignedToStudentProfileId = null)
    {
        Access.RequireAdmin(session);

        var coachQuery = _db.Users.AsNoTracking().Where(u => u.Role == UserRole.Coach);
        if (onlyActive)
            coachQuery = coachQuery.Where(u => u.IsActive);
        var coaches = coachQuery.OrderBy(u => u.FullName).ToList();

        var assignments = _db.CoachStudentAssignments
            .AsNoTracking()
            .Include(a => a.StudentProfile).ThenInclude(s => s.User)
            .ToList();

        if (assignedToStudentProfileId.HasValue)
        {
            var coachIds = assignments
                .Where(a => a.StudentProfileId == assignedToStudentProfileId.Value)
                .Select(a => a.CoachId)
                .ToHashSet();
            coaches = coaches.Where(c => coachIds.Contains(c.Id)).ToList();
        }

        return coaches
            .Select(c =>
            {
                var mine = assignments.Where(a => a.CoachId == c.Id).ToList();
                return new CoachListItem
                {
                    UserId = c.Id,
                    FullName = c.FullName,
                    Email = c.Email,
                    IsActive = c.IsActive,
                    StudentCount = mine.Count,
                    Students = string.Join(", ", mine.Select(a => a.StudentProfile.User.FullName).OrderBy(n => n))
                };
            })
            .ToList();
    }

    public IReadOnlyList<StudyLogItem> GetStudentLogs(UserSession session, int studentProfileId)
    {
        Access.RequireStaff(session);

        if (session.IsCoach &&
            !_db.CoachStudentAssignments.Any(a => a.CoachId == session.Id && a.StudentProfileId == studentProfileId))
            throw new UnauthorizedAccessException("Bu öğrenci size atanmış değil.");

        return _db.StudyLogs
            .AsNoTracking()
            .Where(l => l.StudentProfileId == studentProfileId)
            .OrderByDescending(l => l.StudyDate)
            .ThenByDescending(l => l.Id)
            .Select(l => new StudyLogItem(l.Id, l.StudyDate, l.Topic.Course.Name, l.Topic.Name,
                                          l.Minutes, l.QuestionsSolved, l.Note))
            .ToList();
    }

    public OperationResult AssignCoach(UserSession session, int studentProfileId, int coachUserId)
    {
        Access.RequireAdmin(session);

        if (!_db.StudentProfiles.Any(s => s.Id == studentProfileId))
            return new OperationResult(false, "Öğrenci bulunamadı.");
        if (!_db.Users.Any(u => u.Id == coachUserId && u.Role == UserRole.Coach && u.IsActive))
            return new OperationResult(false, "Koç bulunamadı ya da hesabı pasif.");
        if (_db.CoachStudentAssignments.Any(a => a.CoachId == coachUserId && a.StudentProfileId == studentProfileId))
            return new OperationResult(false, "Bu koç zaten bu öğrenciye atanmış.");

        _db.CoachStudentAssignments.Add(new CoachStudentAssignment
        {
            CoachId = coachUserId,
            StudentProfileId = studentProfileId
        });
        _db.SaveChanges();
        return new OperationResult(true, "Koç atandı.");
    }

    public OperationResult UnassignCoach(UserSession session, int studentProfileId, int coachUserId)
    {
        Access.RequireAdmin(session);

        var link = _db.CoachStudentAssignments
            .FirstOrDefault(a => a.CoachId == coachUserId && a.StudentProfileId == studentProfileId);
        if (link is null)
            return new OperationResult(false, "Böyle bir atama bulunamadı.");

        _db.CoachStudentAssignments.Remove(link);
        _db.SaveChanges();
        return new OperationResult(true, "Atama kaldırıldı.");
    }
}
