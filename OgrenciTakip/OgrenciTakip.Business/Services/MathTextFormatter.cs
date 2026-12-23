using System.Text.RegularExpressions;

namespace OgrenciTakip.Business.Services;

public static class MathTextFormatter
{
    private static readonly Dictionary<char, char> Superscripts = new()
    {
        ['0'] = '⁰', ['1'] = '¹', ['2'] = '²', ['3'] = '³', ['4'] = '⁴',
        ['5'] = '⁵', ['6'] = '⁶', ['7'] = '⁷', ['8'] = '⁸', ['9'] = '⁹',
        ['+'] = '⁺', ['-'] = '⁻', ['='] = '⁼', ['('] = '⁽', [')'] = '⁾',
        ['n'] = 'ⁿ', ['x'] = 'ˣ', ['y'] = 'ʸ', ['a'] = 'ᵃ', ['b'] = 'ᵇ'
    };

    private static readonly Dictionary<char, char> Subscripts = new()
    {
        ['0'] = '₀', ['1'] = '₁', ['2'] = '₂', ['3'] = '₃', ['4'] = '₄',
        ['5'] = '₅', ['6'] = '₆', ['7'] = '₇', ['8'] = '₈', ['9'] = '₉',
        ['n'] = 'ₙ', ['x'] = 'ₓ'
    };

    public static string Format(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        string result = text
            .Replace("<=", "≤")
            .Replace(">=", "≥")
            .Replace("!=", "≠")
            .Replace("=>", "⇒")
            .Replace("->", "→")
            .Replace("sqrt(", "√(");

        // Parantezli üsler: ^(2x+1) -> ⁽²ˣ⁺¹⁾
        result = Regex.Replace(result, @"\^\(([^)]+)\)", m => ConvertChars(m.Groups[1].Value, Superscripts, m.Value));

        // Tekli veya çok basamaklı üsler: ^2, ^3, ^12, ^n, ^x -> ², ³, ¹², ⁿ, ˣ
        result = Regex.Replace(result, @"\^([0-9+\-nxyab]+)", m => ConvertChars(m.Groups[1].Value, Superscripts, m.Value));

        // Alt simgeler: _1, _2, _n -> ₁, ₂, ₙ
        result = Regex.Replace(result, @"_([0-9nx]+)", m => ConvertChars(m.Groups[1].Value, Subscripts, m.Value));

        return result;
    }

    private static string ConvertChars(string raw, Dictionary<char, char> map, string fallback)
    {
        char[] buffer = new char[raw.Length];
        for (int i = 0; i < raw.Length; i++)
        {
            if (!map.TryGetValue(raw[i], out char mapped))
                return fallback;
            buffer[i] = mapped;
        }
        return new string(buffer);
    }
}
