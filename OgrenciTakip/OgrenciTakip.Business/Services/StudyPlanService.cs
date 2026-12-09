using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OgrenciTakip.Business.Services
{
    public class StudentOptionDto
    {
        public int StudentProfileId { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public class StudyTaskDto
    {
        public int Id { get; set; }
        public string DayOfWeekName { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public int TargetQuestionCount { get; set; }
        public string Notes { get; set; } = "-";
        public bool IsCompleted { get; set; }
        public string StatusText => IsCompleted ? "Tamamlandı" : "Bekliyor";
    }

    public class CreateStudyTaskRequest
    {
        public int StudentProfileId { get; set; }
        public int AssignedByUserId { get; set; }
        public string DayOfWeekName { get; set; } = "Pazartesi";
        public string Subject { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public int TargetQuestionCount { get; set; } = 40;
        public string? Notes { get; set; }
    }

    public class StudyPlanService
    {
        private readonly AppDbContext _db;

        private static readonly Dictionary<string, int> DayOrder = new()
        {
            ["Pazartesi"] = 1,
            ["Salı"] = 2,
            ["Çarşamba"] = 3,
            ["Perşembe"] = 4,
            ["Cuma"] = 5,
            ["Cumartesi"] = 6,
            ["Pazar"] = 7
        };

        public StudyPlanService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<StudentOptionDto>> GetSelectableStudentsAsync(User currentUser)
        {
            var query = _db.StudentProfiles
                .Include(sp => sp.User)
                .Where(sp => sp.User.IsActive)
                .AsQueryable();

            if (currentUser.Role == UserRole.Student)
            {
                query = query.Where(sp => sp.UserId == currentUser.Id);
            }
            else if (currentUser.Role == UserRole.Coach)
            {
                query = query.Where(sp => sp.CoachAssignments.Any(ca => ca.IsActive && ca.CoachUserId == currentUser.Id));
            }

            var list = await query.OrderBy(sp => sp.User.FullName).ToListAsync();
            return list.Select(sp => new StudentOptionDto
            {
                StudentProfileId = sp.Id,
                DisplayName = $"{sp.User.FullName} ({sp.ExamType} - {sp.GradeLevel})"
            }).ToList();
        }

        public async Task<List<StudyTaskDto>> GetTasksForStudentAsync(int studentProfileId)
        {
            var tasks = await _db.StudyTasks
                .Where(t => t.StudentProfileId == studentProfileId)
                .ToListAsync();

            return tasks
                .OrderBy(t => DayOrder.TryGetValue(t.DayOfWeekName, out var ord) ? ord : 99)
                .ThenBy(t => t.Id)
                .Select(t => new StudyTaskDto
                {
                    Id = t.Id,
                    DayOfWeekName = t.DayOfWeekName,
                    Subject = t.Subject,
                    Topic = t.Topic,
                    TargetQuestionCount = t.TargetQuestionCount,
                    Notes = string.IsNullOrWhiteSpace(t.Notes) ? "-" : t.Notes,
                    IsCompleted = t.IsCompleted
                })
                .ToList();
        }

        public async Task<(bool Success, string Message)> AddTaskAsync(CreateStudyTaskRequest req)
        {
            if (req.StudentProfileId <= 0)
                return (false, "Lütfen bir öğrenci seçin.");

            if (string.IsNullOrWhiteSpace(req.Subject) || string.IsNullOrWhiteSpace(req.Topic))
                return (false, "Ders ve konu alanları zorunludur.");

            var task = new StudyTask
            {
                StudentProfileId = req.StudentProfileId,
                AssignedByUserId = req.AssignedByUserId,
                DayOfWeekName = req.DayOfWeekName,
                Subject = req.Subject.Trim(),
                Topic = req.Topic.Trim(),
                TargetQuestionCount = req.TargetQuestionCount,
                Notes = req.Notes?.Trim(),
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow
            };

            _db.StudyTasks.Add(task);
            await _db.SaveChangesAsync();
            return (true, "Görev haftalık plana eklendi.");
        }

        public async Task ToggleTaskCompletionAsync(int taskId)
        {
            var task = await _db.StudyTasks.FindAsync(taskId);
            if (task == null) return;

            task.IsCompleted = !task.IsCompleted;
            task.CompletedAt = task.IsCompleted ? DateTime.UtcNow : null;
            await _db.SaveChangesAsync();
        }

        public async Task DeleteTaskAsync(int taskId)
        {
            var task = await _db.StudyTasks.FindAsync(taskId);
            if (task == null) return;

            _db.StudyTasks.Remove(task);
            await _db.SaveChangesAsync();
        }
    }
}