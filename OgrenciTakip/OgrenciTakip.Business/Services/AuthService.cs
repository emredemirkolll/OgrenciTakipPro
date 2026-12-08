using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Business.Security;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;
using System.Threading.Tasks;

namespace OgrenciTakip.Business.Services
{
    public class AuthResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public User? User { get; set; }
    }

    public class AuthService
    {
        private readonly AppDbContext _db;

        public AuthService(AppDbContext db)
        {
            _db = db;
        }

        public async Task EnsureSeedUsersAsync()
        {
            await _db.Database.MigrateAsync();

            if (await _db.Users.AnyAsync())
                return;

            var admin = new User
            {
                FullName = "Sistem Yöneticisi",
                Email = "admin@koclukpro.com",
                PasswordHash = PasswordHasher.Hash("123456"),
                Role = UserRole.Admin,
                IsActive = true
            };

            var coach = new User
            {
                FullName = "Ahmet Koç",
                Email = "koc@koclukpro.com",
                PasswordHash = PasswordHasher.Hash("123456"),
                Role = UserRole.Coach,
                IsActive = true
            };

            var studentUser = new User
            {
                FullName = "Zeynep Öğrenci",
                Email = "ogrenci@koclukpro.com",
                PasswordHash = PasswordHasher.Hash("123456"),
                Role = UserRole.Student,
                IsActive = true,
                StudentProfile = new StudentProfile
                {
                    ExamType = "YKS",
                    GradeLevel = "12. Sınıf",
                    GoalDescription = "Sayısal İlk 10.000"
                }
            };

            _db.Users.AddRange(admin, coach, studentUser);
            await _db.SaveChangesAsync();

            _db.CoachStudents.Add(new CoachStudentAssignment
            {
                CoachUserId = coach.Id,
                StudentProfileId = studentUser.StudentProfile.Id,
                IsActive = true
            });
            await _db.SaveChangesAsync();
        }

        public async Task<AuthResult> LoginAsync(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "E-posta ve parola alanları boş bırakılamaz."
                };
            }

            var user = await _db.Users
                .Include(u => u.StudentProfile)
                .FirstOrDefaultAsync(u => u.Email == email.Trim());

            if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "E-posta veya parola hatalı."
                };
            }

            if (!user.IsActive)
            {
                return new AuthResult
                {
                    Success = false,
                    ErrorMessage = "Hesabınız pasif durumdadır. Yönetici ile iletişime geçin."
                };
            }

            return new AuthResult
            {
                Success = true,
                User = user
            };
        }
    }
}