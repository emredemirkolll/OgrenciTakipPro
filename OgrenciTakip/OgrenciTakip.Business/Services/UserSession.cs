using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

// Giriş yapmış kullanıcının bilgisi. Özellikler sadece okunabilir (kapsülleme).
public sealed class UserSession
{
    internal UserSession(int id, string fullName, string email, UserRole role)
    {
        Id = id;
        FullName = fullName;
        Email = email;
        Role = role;
    }

    public int Id { get; }
    public string FullName { get; }
    public string Email { get; }
    internal UserRole Role { get; }

    public string RoleName => RoleText.Of(Role);
    public bool IsAdmin => Role == UserRole.Admin;
    public bool IsCoach => Role == UserRole.Coach;
    public bool IsStudent => Role == UserRole.Student;
}
