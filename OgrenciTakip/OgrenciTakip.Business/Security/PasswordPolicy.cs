namespace OgrenciTakip.Business.Security;

public static class PasswordPolicy
{
    public static bool TryValidate(string? password, out string error)
    {
        error = string.Empty;

        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            error = "Parola en az 8 karakter olmalı.";
            return false;
        }
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            error = "Parola en az bir harf ve bir rakam içermeli.";
            return false;
        }
        return true;
    }
}
