using OgrenciTakip.Business.Scoring;
using OgrenciTakip.Business.Services;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business;

public static class DemoData
{
    public static readonly (string Label, string Email, string Password, UserRole Role)[] Accounts =
    {
        ("Yönetici", "admin@ogrenci.local", "Admin123!", UserRole.Admin),
        ("Koç", "koc@ogrenci.local", "Coach123!", UserRole.Coach),
        ("Öğrenci", "ogrenci@ogrenci.local", "Student123!", UserRole.Student)
    };

    public static string StudentNumber { get; private set; } = string.Empty;

    public static void Seed(AppDbContext db, IAuthService auth)
    {
        if (!db.Users.Any())
        {
            foreach (var account in Accounts)
            {
                string name = "Demo " + account.Label;
                if (account.Role == UserRole.Admin) name = "Sistem Yöneticisi";
                auth.Register(name, account.Email, account.Password, account.Role);
            }
        }

        if (!db.Courses.Any())
        {
            var data = new Dictionary<string, string[]>
            {
                ["Matematik"] = new[] { "Türev", "Limit", "İntegral", "Fonksiyonlar" },
                ["Fizik"] = new[] { "Kuvvet ve Hareket", "Elektrik", "Optik" },
                ["Kimya"] = new[] { "Atom ve Periyodik Sistem", "Asitler ve Bazlar" },
                ["Türkçe"] = new[] { "Paragraf", "Dil Bilgisi" }
            };

            foreach (var (courseName, topics) in data)
            {
                var course = new Course { Name = courseName };
                foreach (string topic in topics)
                    course.Topics.Add(new Topic { Name = topic });
                db.Courses.Add(course);
            }
            db.SaveChanges();
        }

        var coach = db.Users.FirstOrDefault(u => u.Email == "koc@ogrenci.local");
        var student = db.StudentProfiles.FirstOrDefault(s => s.User.Email == "ogrenci@ogrenci.local");

        if (coach is not null && student is not null && !db.CoachStudentAssignments.Any())
        {
            db.CoachStudentAssignments.Add(new CoachStudentAssignment
            {
                CoachId = coach.Id,
                StudentProfileId = student.Id
            });
            db.SaveChanges();
        }

        if (student is not null && !db.StudyLogs.Any())
        {
            var topicIds = db.Topics.OrderBy(t => t.Id).Select(t => t.Id).Take(3).ToList();
            for (int i = 0; i < topicIds.Count; i++)
            {
                db.StudyLogs.Add(new StudyLog
                {
                    StudentProfileId = student.Id,
                    TopicId = topicIds[i],
                    StudyDate = DateTime.Today.AddDays(-(topicIds.Count - 1 - i)),
                    Minutes = 45 + 15 * i,
                    QuestionsSolved = 20 + 10 * i,
                    Note = "Örnek çalışma kaydı"
                });
            }
            db.SaveChanges();
        }

        if (student is not null && !db.ExamResults.Any())
        {
            var tyt = ExamScoringFactory.Resolve("TYT");
            db.ExamResults.AddRange(
                new ExamResult
                {
                    StudentProfileId = student.Id,
                    ExamName = "Türkiye Geneli TYT - 1",
                    ExamType = "TYT",
                    ExamDate = DateTime.Today.AddDays(-14),
                    TotalQuestions = 120,
                    CorrectCount = 72,
                    WrongCount = 16,
                    BlankCount = 32,
                    NetScore = tyt.CalculateNet(72, 16)
                },
                new ExamResult
                {
                    StudentProfileId = student.Id,
                    ExamName = "Türkiye Geneli TYT - 2",
                    ExamType = "TYT",
                    ExamDate = DateTime.Today.AddDays(-4),
                    TotalQuestions = 120,
                    CorrectCount = 81,
                    WrongCount = 12,
                    BlankCount = 27,
                    NetScore = tyt.CalculateNet(81, 12)
                });
            db.SaveChanges();
        }

        if (student is not null && !db.StudyTasks.Any())
        {
            db.StudyTasks.AddRange(
                new StudyTask
                {
                    StudentProfileId = student.Id,
                    AssignedByUserId = coach?.Id,
                    Title = "Türev 40 soru çözümü ve konu tekrarı",
                    CourseName = "Matematik",
                    DueDate = DateTime.Today,
                    TargetMinutes = 60,
                    IsCompleted = true,
                    CompletedAt = DateTime.UtcNow
                },
                new StudyTask
                {
                    StudentProfileId = student.Id,
                    AssignedByUserId = coach?.Id,
                    Title = "Paragraf hız testi (25 soru)",
                    CourseName = "Türkçe",
                    DueDate = DateTime.Today,
                    TargetMinutes = 35,
                    IsCompleted = false
                },
                new StudyTask
                {
                    StudentProfileId = student.Id,
                    Title = "Elektrik ünitesi özet çıkarma",
                    CourseName = "Fizik",
                    DueDate = DateTime.Today.AddDays(1),
                    TargetMinutes = 45,
                    IsCompleted = false
                });
            db.SaveChanges();
        }

        if (coach is not null && student is not null && !db.CoachingNotes.Any())
        {
            db.CoachingNotes.Add(new CoachingNote
            {
                CoachId = coach.Id,
                StudentProfileId = student.Id,
                MeetingDate = DateTime.Today.AddDays(-3),
                Summary = "TYT Matematik netleri 68'den 78'e yükseldi. Paragraf süresi 42 dakikaya indi.",
                NextGoal = "Haftaya kadar Türev konusunu bitirip 1 adet AYT Sayısal denemesi çözülecek."
            });
            db.SaveChanges();
        }

        if (!db.Announcements.Any())
        {
            db.Announcements.Add(new Announcement
            {
                AuthorName = "Sistem Yöneticisi (Yönetici)",
                Title = "Hafta Sonu Türkiye Geneli Deneme Sınavı",
                Content = "Cumartesi günü TYT, Pazar günü AYT deneme sonuçlarınızı 'Denemelerim' sekmesinden sisteme girmeyi unutmayın."
            });
            db.SaveChanges();
        }

        StudentNumber = student?.StudentNumber ?? string.Empty;
    }
}
