using System.Net.Mail;

namespace OgrenciTakip.Business.Security;

public static class EmailValidator
{
    // Sık yapılan yazım hataları: hatalı alan adı -> doğrusu
    private static readonly Dictionary<string, string> CommonTypos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmail.co"] = "gmail.com",
        ["gmail.con"] = "gmail.com",
        ["gmail.comm"] = "gmail.com",
        ["gmail.cm"] = "gmail.com",
        ["gmial.com"] = "gmail.com",
        ["gmai.com"] = "gmail.com",
        ["hotmail.con"] = "hotmail.com",
        ["hotmial.com"] = "hotmail.com",
        ["outlook.con"] = "outlook.com",
        ["yahoo.con"] = "yahoo.com",
        ["icloud.con"] = "icloud.com"
    };

    public static bool TryValidate(string? email, out string error)
    {
        error = string.Empty;
        string value = (email ?? string.Empty).Trim();

        if (value.Length == 0)
        {
            error = "E-posta boş olamaz.";
            return false;
        }

        MailAddress parsed;
        try
        {
            parsed = new MailAddress(value);
        }
        catch (FormatException)
        {
            error = "Geçerli bir e-posta adresi girin (örn. ad@site.com).";
            return false;
        }

        if (!string.Equals(parsed.Address, value, StringComparison.OrdinalIgnoreCase))
        {
            error = "Geçerli bir e-posta adresi girin (örn. ad@site.com).";
            return false;
        }

        string host = parsed.Host;
        string[] labels = host.Split('.');
        if (labels.Length < 2 || labels.Any(l => l.Length == 0) || labels[^1].Length < 2)
        {
            error = "E-posta alan adı geçersiz görünüyor.";
            return false;
        }

        if (CommonTypos.TryGetValue(host, out string? fix))
        {
            error = $"Alan adı hatalı görünüyor. {fix} mi demek istediniz?";
            return false;
        }

        return true;
    }
}
