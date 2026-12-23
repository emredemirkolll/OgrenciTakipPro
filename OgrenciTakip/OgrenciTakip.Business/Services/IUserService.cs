namespace OgrenciTakip.Business.Services;

// Grid'de kutucukla düzenlenebilsin diye record değil sınıf.
public sealed class UserListItem
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public interface IUserService
{
    IReadOnlyList<UserListItem> GetAll();
    OperationResult SetActive(int userId, bool isActive, int actingUserId);
    OperationResult UpdateUser(UserSession session, int targetUserId, string fullName);
    OperationResult DeleteUser(UserSession session, int targetUserId);
}
