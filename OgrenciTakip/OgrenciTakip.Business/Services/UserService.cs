using Microsoft.EntityFrameworkCore;
using OgrenciTakip.Data;

namespace OgrenciTakip.Business.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db)
    {
        _db = db;
    }

    public IReadOnlyList<UserListItem> GetAll()
    {
        var users = _db.Users
            .Include(u => u.StudentProfile)
            .OrderBy(u => u.FullName)
            .ToList();

        return users
            .Select(u => new UserListItem
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = RoleText.Of(u.Role),
                StudentNumber = u.StudentProfile?.StudentNumber ?? string.Empty,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt.ToLocalTime()
            })
            .ToList();
    }

    public OperationResult SetActive(int userId, bool isActive, int actingUserId)
    {
        var user = _db.Users.Find(userId);
        if (user is null)
            return new OperationResult(false, "Kullanıcı bulunamadı.");

        if (userId == actingUserId && !isActive)
            return new OperationResult(false, "Kendi hesabınızı pasif yapamazsınız.");

        user.IsActive = isActive;
        _db.SaveChanges();
        return new OperationResult(true, "Kullanıcı güncellendi.");
    }

    public OperationResult UpdateUser(UserSession session, int targetUserId, string fullName)
    {
        Access.RequireAdmin(session);
        fullName = (fullName ?? string.Empty).Trim();
        if (fullName.Length < 3)
            return new OperationResult(false, "Ad Soyad en az 3 karakter olmalıdır.");

        var user = _db.Users.FirstOrDefault(u => u.Id == targetUserId);
        if (user is null)
            return new OperationResult(false, "Kullanıcı bulunamadı.");

        user.FullName = fullName;
        _db.SaveChanges();
        return new OperationResult(true, "Kullanıcı adı güncellendi.");
    }

    public OperationResult DeleteUser(UserSession session, int targetUserId)
    {
        Access.RequireAdmin(session);
        if (session.Id == targetUserId)
            return new OperationResult(false, "Kendi yönetici hesabınızı silemezsiniz.");

        var user = _db.Users.FirstOrDefault(u => u.Id == targetUserId);
        if (user is null)
            return new OperationResult(false, "Kullanıcı bulunamadı.");

        var profile = _db.StudentProfiles.FirstOrDefault(s => s.UserId == targetUserId);
        if (profile is not null)
        {
            bool hasActivity = _db.StudyLogs.Any(l => l.StudentProfileId == profile.Id)
                               || _db.AiQuizzes.Any(q => q.StudentProfileId == profile.Id)
                               || _db.CoachStudentAssignments.Any(a => a.StudentProfileId == profile.Id);
            if (hasActivity)
                return new OperationResult(false, "Bu öğrencinin çalışma/koçluk kaydı var. Silmek yerine pasif yapabilirsiniz.");
            _db.StudentProfiles.Remove(profile);
        }

        if (_db.CoachStudentAssignments.Any(a => a.CoachId == targetUserId))
            return new OperationResult(false, "Bu koça atanmış öğrenciler var. Önce atamaları kaldırın.");

        _db.Users.Remove(user);
        _db.SaveChanges();
        return new OperationResult(true, "Kullanıcı silindi.");
    }
}
