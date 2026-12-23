using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public sealed record LoginResult(UserSession? Session, string Message)
{
    public bool Success => Session is not null;
}

public interface IAuthService
{
    // identifier: e-posta ya da (öğrenciler için) öğrenci numarası
    LoginResult Login(string identifier, string password, UserRole expectedRole);
    OperationResult Register(string fullName, string email, string password, UserRole role);
    OperationResult ChangePassword(int userId, string currentPassword, string newPassword);
}
