using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Fixora.Support;

public static partial class Php
{
    public static string NumberFormat(double n, int decimals = 0)
    {
        var rounded = Round(n, decimals);
        var format = decimals > 0 ? "#,##0." + new string('0', decimals) : "#,##0";
        return rounded.ToString(format, CultureInfo.InvariantCulture);
    }

    public static double Round(double n, int precision = 0)
    {
        return Math.Round(n, precision, MidpointRounding.AwayFromZero);
    }

    public static double Floor(double n)
    {
        return Math.Floor(n);
    }

    public static double Fmod(double a, double b)
    {
        return a % b;
    }

    public static string StrPad(string s, int length, string pad = " ", bool left = false)
    {
        if (s.Length >= length)
        {
            return s;
        }
        return left ? s.PadLeft(length, pad[0]) : s.PadRight(length, pad[0]);
    }

    public static string StrPadLeft(string s, int length, string pad = "0")
    {
        return StrPad(s, length, pad, true);
    }

    public static string Ucfirst(string s)
    {
        return string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }

    public static string Ucwords(string s)
    {
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s);
    }

    public static string MbSubstr(string? s, int start, int? length = null)
    {
        s ??= "";
        if (start >= s.Length)
        {
            return "";
        }
        var len = length ?? s.Length - start;
        len = Math.Min(len, s.Length - start);
        return s.Substring(start, len);
    }

    public static string MbStrtoupper(string? s)
    {
        return (s ?? "").ToUpperInvariant();
    }

    public static string MbStrtolower(string? s)
    {
        return (s ?? "").ToLowerInvariant();
    }

    public static int MbStrlen(string? s)
    {
        return (s ?? "").Length;
    }

    public static string Trim(string? s)
    {
        return (s ?? "").Trim();
    }

    public static string Ltrim(string? s, string chars = " ")
    {
        return (s ?? "").TrimStart(chars.ToCharArray());
    }

    public static string Rtrim(string? s, string chars = " ")
    {
        return (s ?? "").TrimEnd(chars.ToCharArray());
    }

    public static string RawUrlEncode(string s)
    {
        return Uri.EscapeDataString(s);
    }

    public static string Nl2br(string? s)
    {
        return (s ?? "").Replace("\r\n", "<br>").Replace("\n", "<br>");
    }

    public static string Htmlspecialchars(string? s)
    {
        return System.Net.WebUtility.HtmlEncode(s ?? "");
    }

    public static string PregQuote(string s)
    {
        return Regex.Escape(s);
    }

    public static string Implode(string glue, IEnumerable<object?> items)
    {
        return string.Join(glue, items.Select(i => i?.ToString() ?? ""));
    }

    public static string[] Explode(string separator, string? s)
    {
        return (s ?? "").Split(separator);
    }

    public static bool InArray(object? needle, IEnumerable<object?> haystack)
    {
        return haystack.Any(h => Equals(h, needle) || (h?.ToString() == needle?.ToString()));
    }

    public static string Strrev(string s)
    {
        var chars = s.ToCharArray();
        Array.Reverse(chars);
        return new string(chars);
    }

    public static string Random(int length)
    {
        const string alphabet = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var sb = new StringBuilder();
        for (var i = 0; i < length; i++)
        {
            sb.Append(alphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(alphabet.Length)]);
        }
        return sb.ToString();
    }

    public static int RandomInt(int min, int max)
    {
        return System.Security.Cryptography.RandomNumberGenerator.GetInt32(min, max + 1);
    }

    public static double Deg2rad(double deg)
    {
        return deg * Math.PI / 180.0;
    }

    public static string Slug(string s)
    {
        var lower = Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]+", "-");
        return lower.Trim('-');
    }

    public static string Money(double n)
    {
        return NumberFormat(n, 2);
    }
}
