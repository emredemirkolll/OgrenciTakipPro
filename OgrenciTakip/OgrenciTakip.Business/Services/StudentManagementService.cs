using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Business.Security;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OgrenciTakip.Business.Services
{
    public class StudentListItemDto
    {
        public int UserId { get; set; }
        public int StudentProfileId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ExamType { get; set; } = string.Empty;
        public string GradeLevel { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string GoalDescription { get; set; } = string.Empty;
        public string AssignedCoachName { get; set; } = "Atanmadı";
        public bool IsActive { get; set; }
    }

    public class CreateStudentRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = "123456";
        public string ExamType { get; set; } = "YKS";
        public string GradeLevel { get; set; } = "12. Sınıf";
        public string? PhoneNumber { get; set; }
        public string? GoalDescription { get; set; }
        public int? CoachUserId { get; set; }
    }

    public class StudentManagementService
    {
        private readonly AppDbContext _db;

        public StudentManagementService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<StudentListItemDto>> GetStudentsAsync(User currentUser)
        {
            var query = _db.StudentProfiles
                .Include(sp => sp.User)
                .Include(sp => sp.CoachAssignments.Where(ca => ca.IsActive))
                .ThenInclude(ca => ca.CoachUser)
                .AsQueryable();

            // Koç giriş yaptıysa sadece kendisine atanmış öğrencileri görür; Admin tümünü görür
            if (currentUser.Role == UserRole.Coach)
            {
                query = query.Where(sp => sp.CoachAssignments.Any(ca => ca.IsActive && ca.CoachUserId == currentUser.Id));
            }

            var list = await query
                .OrderByDescending(sp => sp.User.CreatedAt)
                .ToListAsync();

            return list.Select(sp =>
            {
                var activeCoach = sp.CoachAssignments.FirstOrDefault(ca => ca.IsActive)?.CoachUser;
                return new StudentListItemDto
                {
                    UserId = sp.UserId,
                    StudentProfileId = sp.Id,
                    FullName = sp.User.FullName,
                    Email = sp.User.Email,
                    ExamType = sp.ExamType,
                    GradeLevel = sp.GradeLevel,
                    PhoneNumber = sp.PhoneNumber ?? "-",
                    GoalDescription = sp.GoalDescription ?? "-",
                    AssignedCoachName = activeCoach != null ? activeCoach.FullName : "Atanmadı",
                    IsActive = sp.User.IsActive
                };
            }).ToList();
        }

        public async Task<List<User>> GetActiveCoachesAsync()
        {
            return await _db.Users
                .Where(u => u.Role == UserRole.Coach && u.IsActive)
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }

        public async Task<(bool Success, string Message)> CreateStudentAsync(CreateStudentRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Email))
                return (false, "Ad Soyad ve E-posta alanları zorunludur.");

            if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 4)
                return (false, "Parola en az 4 karakter olmalıdır.");

            string cleanEmail = req.Email.Trim();
            bool emailExists = await _db.Users.AnyAsync(u => u.Email == cleanEmail);
            if (emailExists)
                return (false, "Bu e-posta adresi sistemde zaten kayıtlı.");

            var user = new User
            {
                FullName = req.FullName.Trim(),
                Email = cleanEmail,
                PasswordHash = PasswordHasher.Hash(req.Password),
                Role = UserRole.Student,
                IsActive = true,
                StudentProfile = new StudentProfile
                {
                    ExamType = string.IsNullOrWhiteSpace(req.ExamType) ? "YKS" : req.ExamType.Trim(),
                    GradeLevel = string.IsNullOrWhiteSpace(req.GradeLevel) ? "12. Sınıf" : req.GradeLevel.Trim(),
                    PhoneNumber = req.PhoneNumber?.Trim(),
                    GoalDescription = req.GoalDescription?.Trim()
                }
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            if (req.CoachUserId.HasValue && req.CoachUserId.Value > 0)
            {
                _db.CoachStudents.Add(new CoachStudentAssignment
                {
                    CoachUserId = req.CoachUserId.Value,
                    StudentProfileId = user.StudentProfile.Id,
                    IsActive = true
                });
                await _db.SaveChangesAsync();
            }

            return (true, "Öğrenci kaydı başarıyla oluşturuldu.");
        }

        public async Task ToggleStudentStatusAsync(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return;

            user.IsActive = !user.IsActive;
            await _db.SaveChangesAsync();
        }
    }
}