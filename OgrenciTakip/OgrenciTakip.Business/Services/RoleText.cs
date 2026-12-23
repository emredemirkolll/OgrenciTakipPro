using OgrenciTakip.Data.Entities;

namespace OgrenciTakip.Business.Services;

public static class RoleText
{
    public static string Of(UserRole role) => role switch
    {
        UserRole.Admin => "Yönetici",
        UserRole.Coach => "Koç",
        UserRole.Student => "Öğrenci",
        _ => role.ToString()
    };
}
