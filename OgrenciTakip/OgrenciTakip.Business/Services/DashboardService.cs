using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db)
    {
        _db = db;
    }

    public DashboardSummary GetSummary(UserSession session)
    {
        if (session.IsAdmin)
        {
            int totalUsers = _db.Users.Count();
            int totalStudents = _db.Users.Count(u => u.Role == UserRole.Student && u.IsActive);
            int totalCoaches = _db.Users.Count(u => u.Role == UserRole.Coach && u.IsActive);
            int totalCourses = _db.Courses.Count();
            int totalTopics = _db.Topics.Count();
            int totalLogs = _db.StudyLogs.Count();

            return new DashboardSummary(
                $"Hoş geldin, {session.FullName}",
                "Sistem genel durumu ve aktif kayıt özetleri aşağıdadır.",
                new[]
                {
                    new DashboardCard("Aktif Öğrenci", totalStudents.ToString(), $"Toplam {totalUsers} kayıtlı kullanıcı"),
                    new DashboardCard("Aktif Koç", totalCoaches.ToString(), $"{_db.CoachStudentAssignments.Count()} aktif koç-öğrenci eşleşmesi"),
                    new DashboardCard("Ders ve Konu", $"{totalCourses} / {totalTopics}", "Sistemde tanımlı müfredat"),
                    new DashboardCard("Çalışma Kaydı", totalLogs.ToString(), "Tüm öğrencilerin girdiği toplam oturum")
                });
        }

        if (session.IsCoach)
        {
            var studentIds = _db.CoachStudentAssignments
                .Where(a => a.CoachId == session.Id)
                .Select(a => a.StudentProfileId)
                .ToList();

            var logs = _db.StudyLogs
                .Where(l => studentIds.Contains(l.StudentProfileId))
                .Select(l => new { l.Minutes, l.QuestionsSolved, l.StudyDate })
                .ToList();

            int totalMinutes = logs.Sum(x => x.Minutes);
            int totalQuestions = logs.Sum(x => x.QuestionsSolved);
            int activeToday = logs.Count(x => x.StudyDate == DateTime.Today);

            return new DashboardSummary(
                $"Hoş geldin, {session.FullName}",
                "Size atanmış öğrencilerin güncel çalışma özeti.",
                new[]
                {
                    new DashboardCard("Atanan Öğrenci", studentIds.Count.ToString(), "Takibinizdeki aktif öğrenci sayısı"),
                    new DashboardCard("Toplam Çalışma", $"{totalMinutes} dk", $"{logs.Count} çalışma oturumu"),
                    new DashboardCard("Çözülen Soru", totalQuestions.ToString(), "Öğrencilerinizin toplam soru sayısı"),
                    new DashboardCard("Bugünkü Kayıtlar", activeToday.ToString(), DateTime.Today.ToString("dd.MM.yyyy"))
                });
        }

        // Öğrenci özeti
        var profile = _db.StudentProfiles
            .Include(s => s.Assignments).ThenInclude(a => a.Coach)
            .FirstOrDefault(s => s.UserId == session.Id);

        int profileId = profile?.Id ?? 0;
        var myLogs = _db.StudyLogs
            .Where(l => l.StudentProfileId == profileId)
            .Select(l => new { l.Minutes, l.QuestionsSolved })
            .ToList();

        var myQuizzes = _db.AiQuizzes
            .Where(q => q.StudentProfileId == profileId && q.IsCompleted)
            .Select(q => new { q.CorrectCount, q.QuestionCount })
            .ToList();

        int aiTotalQ = myQuizzes.Sum(q => q.QuestionCount);
        int aiCorrectQ = myQuizzes.Sum(q => q.CorrectCount);
        string aiRate = aiTotalQ == 0 ? "Henüz yok" : $"%{Math.Round(100.0 * aiCorrectQ / aiTotalQ)}";
        string coachNames = profile is null || profile.Assignments.Count == 0
            ? "Henüz atanmadı"
            : string.Join(", ", profile.Assignments.Select(a => a.Coach.FullName));

        return new DashboardSummary(
            $"Hoş geldin, {session.FullName}",
            $"Öğrenci No: {profile?.StudentNumber ?? "-"}  •  Koç: {coachNames}",
            new[]
            {
                new DashboardCard("Toplam Çalışma Süresi", $"{myLogs.Sum(x => x.Minutes)} dk", $"{myLogs.Count} çalışma kaydı"),
                new DashboardCard("Çözülen Soru", myLogs.Sum(x => x.QuestionsSolved).ToString(), "Çalışma kayıtlarındaki toplam"),
                new DashboardCard("AI Test Başarısı", aiRate, $"{myQuizzes.Count} tamamlanan AI testi ({aiCorrectQ}/{aiTotalQ})"),
                new DashboardCard("Danışman Koç", coachNames, "Atanmış eğitim koçunuz")
            });
    }
}
