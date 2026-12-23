using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Business.Security;
using OgrenciTakip.Data;
using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public class AuthService : IAuthService
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

    private readonly AppDbContext _db;
    private readonly Dictionary<string, (int Fails, DateTime LockedUntil)> _attempts =
        new(StringComparer.OrdinalIgnoreCase);

    public AuthService(AppDbContext db)
    {
        _db = db;
    }

    public LoginResult Login(string identifier, string password, UserRole expectedRole)
    {
        identifier = (identifier ?? string.Empty).Trim();
        if (identifier.Length == 0 || string.IsNullOrEmpty(password))
            return Fail("Kullanıcı bilgisi ve parola gerekli.");

        if (_attempts.TryGetValue(identifier, out var attempt) && attempt.LockedUntil > DateTime.UtcNow)
        {
            int seconds = (int)Math.Ceiling((attempt.LockedUntil - DateTime.UtcNow).TotalSeconds);
            return Fail($"Çok fazla hatalı deneme. {seconds} saniye sonra tekrar deneyin.");
        }

        User? user = FindUser(identifier);
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            RegisterFailure(identifier);
            return Fail("Giriş bilgileri hatalı.");
        }

        _attempts.Remove(identifier);

        // Aşağıdaki mesajlar sadece parola doğruysa gösterilir.
        if (!user.IsActive)
            return Fail("Hesabınız pasif durumda. Lütfen yönetici ile iletişime geçin.");

        if (user.Role != expectedRole)
            return Fail($"Bu hesap bir {RoleText.Of(user.Role)} hesabı. Lütfen doğru giriş türünü seçin.");

        var session = new UserSession(user.Id, user.FullName, user.Email, user.Role);
        return new LoginResult(session, "Giriş başarılı.");
    }

    public OperationResult Register(string fullName, string email, string password, UserRole role)
    {
        fullName = (fullName ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim();

        if (fullName.Length == 0)
            return new OperationResult(false, "Ad soyad boş olamaz.");
        if (!EmailValidator.TryValidate(email, out string emailError))
            return new OperationResult(false, emailError);
        if (!PasswordPolicy.TryValidate(password, out string passwordError))
            return new OperationResult(false, passwordError);
        if (_db.Users.Any(u => u.Email == email))
            return new OperationResult(false, "Bu e-posta zaten kayıtlı.");

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = PasswordHasher.Hash(password),
            Role = role
        };

        string message = "Kayıt oluşturuldu.";
        if (role == UserRole.Student)
        {
            string number = NextStudentNumber();
            user.StudentProfile = new StudentProfile { StudentNumber = number };
            message = $"Kayıt oluşturuldu. Öğrenci numarası: {number}";
        }

        _db.Users.Add(user);
        _db.SaveChanges();
        return new OperationResult(true, message);
    }

    public OperationResult ChangePassword(int userId, string currentPassword, string newPassword)
    {
        var user = _db.Users.Find(userId);
        if (user is null)
            return new OperationResult(false, "Kullanıcı bulunamadı.");
        if (!PasswordHasher.Verify(currentPassword ?? string.Empty, user.PasswordHash))
            return new OperationResult(false, "Mevcut parola hatalı.");
        if (!PasswordPolicy.TryValidate(newPassword, out string passwordError))
            return new OperationResult(false, passwordError);

        user.PasswordHash = PasswordHasher.Hash(newPassword);
        _db.SaveChanges();
        return new OperationResult(true, "Parolanız değiştirildi.");
    }

    private User? FindUser(string identifier)
    {
        if (identifier.Contains('@'))
            return _db.Users.FirstOrDefault(u => u.Email == identifier);

        // Öğrenci numarası ile giriş
        var profile = _db.StudentProfiles
            .Include(s => s.User)
            .FirstOrDefault(s => s.StudentNumber == identifier);
        return profile?.User;
    }

    // Öğrenci numarası: yıl + 4 haneli sıra (örn. 20260001)
    private string NextStudentNumber()
    {
        string prefix = DateTime.Today.Year.ToString();
        int max = _db.StudentProfiles
            .Where(s => s.StudentNumber.StartsWith(prefix))
            .Select(s => s.StudentNumber)
            .AsEnumerable()
            .Select(n => int.TryParse(n.Substring(prefix.Length), out int v) ? v : 0)
            .DefaultIfEmpty(0)
            .Max();

        int next = max + 1;
        string candidate;
        do
        {
            candidate = prefix + next.ToString("D4");
            next++;
        } while (_db.StudentProfiles.Any(s => s.StudentNumber == candidate));

        return candidate;
    }

    private void RegisterFailure(string identifier)
    {
        _attempts.TryGetValue(identifier, out var current);
        int fails = current.Fails + 1;
        _attempts[identifier] = fails >= MaxFailedAttempts
            ? (0, DateTime.UtcNow.Add(LockDuration))
            : (fails, DateTime.MinValue);
    }

    private static LoginResult Fail(string message) => new LoginResult(null, message);
}
