using System.Text.RegularExpressions;

namespace Fixora.Support;

public static class Phone
{
    public static string? Normalize(string? v)
    {
        if (v == null)
        {
            return null;
        }
        var d = Regex.Replace(v, @"\D", "");
        if (d.StartsWith("966"))
        {
            d = d.Substring(3);
        }
        if (d.StartsWith("0"))
        {
            d = d.Substring(1);
        }
        if (d.Length != 9)
        {
            return v.Trim();
        }

        return "0" + d.Substring(0, 2) + "-" + d.Substring(2, 3) + "-" + d.Substring(5, 4);
    }

    public static bool LooksLikePhone(string? v)
    {
        return v != null && !v.Contains('@') && Regex.IsMatch(v.Trim(), @"^[\d\s+\-()]{9,}$");
    }

    public static string Digits(string? stored)
    {
        return Regex.Replace(stored ?? "", @"\D", "").TrimStart('0');
    }

    public static string Local(string? stored)
    {
        var d = Digits(stored);

        return d.Length == 9 ? d.Substring(0, 2) + " " + d.Substring(2, 3) + " " + d.Substring(5, 4) : stored ?? "";
    }

    public static string Masked(string? stored)
    {
        var d = Digits(stored);

        return d.Length == 9 ? "+966 " + d.Substring(0, 2) + " ••• " + d.Substring(5, 4) : stored ?? "";
    }
}
