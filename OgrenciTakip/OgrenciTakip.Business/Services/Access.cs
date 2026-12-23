namespace OgrenciTakip.Business.Services;

// Servis katmanında rol doğrulaması: yetkisiz çağrı hata fırlatır.
internal static class Access
{
    public static void RequireAdmin(UserSession session)
    {
        if (session is null || !session.IsAdmin)
            throw new UnauthorizedAccessException("Bu işlem için yönetici yetkisi gerekir.");
    }

    public static void RequireStaff(UserSession session)
    {
        if (session is null || !(session.IsAdmin || session.IsCoach))
            throw new UnauthorizedAccessException("Bu işlem için yönetici ya da koç yetkisi gerekir.");
    }
}
