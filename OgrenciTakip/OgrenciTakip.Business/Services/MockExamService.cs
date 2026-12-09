using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OgrenciTakip.Business.Services
{
    public class MockExamDto
    {
        public int Id { get; set; }
        public string ExamName { get; set; } = string.Empty;
        public string ExamType { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string ExamDateText { get; set; } = string.Empty;
        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int EmptyCount { get; set; }
        public double NetScore { get; set; }
    }

    public class ExamAnalyticsSummaryDto
    {
        public int TotalExamCount { get; set; }
        public double AverageNet { get; set; }
        public double HighestNet { get; set; }
        public string LatestTrendText { get; set; } = "-";
    }

    public class AddMockExamRequest
    {
        public int StudentProfileId { get; set; }
        public string ExamName { get; set; } = string.Empty;
        public string ExamType { get; set; } = "YKS";
        public string Subject { get; set; } = "Genel";
        public DateTime ExamDate { get; set; } = DateTime.Today;
        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int EmptyCount { get; set; }
    }

    public class MockExamService
    {
        private readonly AppDbContext _db;

        public MockExamService(AppDbContext db)
        {
            _db = db;
        }

        public static double CalculateNet(string examType, int correct, int wrong)
        {
            double penaltyDivisor = string.Equals(examType, "LGS", StringComparison.OrdinalIgnoreCase) ? 3.0 : 4.0;
            double net = correct - (wrong / penaltyDivisor);
            return Math.Round(net, 2);
        }

        public async Task<List<StudentOptionDto>> GetSelectableStudentsAsync(User currentUser)
        {
            var query = _db.StudentProfiles
                .Include(sp => sp.User)
                .Where(sp => sp.User.IsActive)
                .AsQueryable();

            if (currentUser.Role == UserRole.Student)
                query = query.Where(sp => sp.UserId == currentUser.Id);
            else if (currentUser.Role == UserRole.Coach)
                query = query.Where(sp => sp.CoachAssignments.Any(ca => ca.IsActive && ca.CoachUserId == currentUser.Id));

            var list = await query.OrderBy(sp => sp.User.FullName).ToListAsync();
            return list.Select(sp => new StudentOptionDto
            {
                StudentProfileId = sp.Id,
                DisplayName = $"{sp.User.FullName} ({sp.ExamType} - {sp.GradeLevel})"
            }).ToList();
        }

        public async Task<(List<MockExamDto> Results, ExamAnalyticsSummaryDto Summary)> GetStudentExamsAsync(int studentProfileId)
        {
            var entities = await _db.MockExamResults
                .Where(e => e.StudentProfileId == studentProfileId)
                .OrderByDescending(e => e.ExamDate)
                .ThenByDescending(e => e.Id)
                .ToListAsync();

            var dtos = entities.Select(e => new MockExamDto
            {
                Id = e.Id,
                ExamName = e.ExamName,
                ExamType = e.ExamType,
                Subject = e.Subject,
                ExamDateText = e.ExamDate.ToString("dd.MM.yyyy"),
                CorrectCount = e.CorrectCount,
                WrongCount = e.WrongCount,
                EmptyCount = e.EmptyCount,
                NetScore = e.NetScore
            }).ToList();

            var summary = new ExamAnalyticsSummaryDto
            {
                TotalExamCount = entities.Count,
                AverageNet = entities.Count == 0 ? 0 : Math.Round(entities.Average(x => x.NetScore), 2),
                HighestNet = entities.Count == 0 ? 0 : Math.Round(entities.Max(x => x.NetScore), 2)
            };

            if (entities.Count >= 2)
            {
                double diff = Math.Round(entities[0].NetScore - entities[1].NetScore, 2);
                summary.LatestTrendText = diff >= 0 ? $"+{diff:0.00} Net Artış" : $"{diff:0.00} Net Düşüş";
            }
            else if (entities.Count == 1)
            {
                summary.LatestTrendText = $"{entities[0].NetScore:0.00} Net (İlk Kayıt)";
            }

            return (dtos, summary);
        }

        public async Task<(bool Success, string Message)> AddExamResultAsync(AddMockExamRequest req)
        {
            if (req.StudentProfileId <= 0)
                return (false, "Lütfen bir öğrenci seçin.");

            if (string.IsNullOrWhiteSpace(req.ExamName))
                return (false, "Deneme adı zorunludur.");

            if (req.CorrectCount < 0 || req.WrongCount < 0 || req.EmptyCount < 0)
                return (false, "Doğru, yanlış ve boş sayıları negatif olamaz.");

            double net = CalculateNet(req.ExamType, req.CorrectCount, req.WrongCount);

            var entity = new MockExamResult
            {
                StudentProfileId = req.StudentProfileId,
                ExamName = req.ExamName.Trim(),
                ExamType = req.ExamType,
                Subject = string.IsNullOrWhiteSpace(req.Subject) ? "Genel" : req.Subject.Trim(),
                ExamDate = req.ExamDate.Date,
                CorrectCount = req.CorrectCount,
                WrongCount = req.WrongCount,
                EmptyCount = req.EmptyCount,
                NetScore = net
            };

            _db.MockExamResults.Add(entity);
            await _db.SaveChangesAsync();
            return (true, $"Deneme kaydedildi. Hesaplanan Net: {net:0.00}");
        }

        public async Task DeleteExamResultAsync(int examId)
        {
            var item = await _db.MockExamResults.FindAsync(examId);
            if (item == null) return;

            _db.MockExamResults.Remove(item);
            await _db.SaveChangesAsync();
        }
    }
}