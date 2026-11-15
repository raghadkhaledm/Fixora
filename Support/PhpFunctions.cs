using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Fixora.Support.Views;

namespace Fixora.Support;

public static partial class Php
{
    private static double D(object? v) => Blade.ToDouble(v);

    private static string S(object? v) => Blade.ToStr(v);

    public static string NumberFormat(object? n, int decimals = 0) => NumberFormat(D(n), decimals);

    public static double Round(object? n, int precision = 0) => Round(D(n), precision);

    public static double Floor(object? n) => Math.Floor(D(n));

    public static double Ceil(object? n) => Math.Ceiling(D(n));

    public static double Abs(object? n) => Math.Abs(D(n));

    public static dynamic Max(params object?[] values)
    {
        var items = values.Length == 1 && values[0] is IEnumerable e && values[0] is not string ? e.Cast<object?>().ToArray() : values;

        return items.OrderByDescending(v => D(v)).First()!;
    }

    public static dynamic Min(params object?[] values)
    {
        var items = values.Length == 1 && values[0] is IEnumerable e && values[0] is not string ? e.Cast<object?>().ToArray() : values;

        return items.OrderBy(v => D(v)).First()!;
    }

    public static int Count(object? v) => Blade.Count(v);

    public static int Intval(object? v) => Blade.ToInt(v);

    public static double Floatval(object? v) => Blade.ToDouble(v);

    public static string Strtolower(object? s) => S(s).ToLowerInvariant();

    public static string Strtoupper(object? s) => S(s).ToUpperInvariant();

    public static string Ucfirst(object? s) => Ucfirst(S(s));

    public static string Ucwords(object? s) => Ucwords(S(s));

    public static string Trim(object? s) => S(s).Trim();

    public static string Rtrim(object? s, string chars = " \t\n\r\0\v") => S(s).TrimEnd(chars.ToCharArray());

    public static string Ltrim(object? s, string chars = " \t\n\r\0\v") => S(s).TrimStart(chars.ToCharArray());

    public static int Strlen(object? s) => S(s).Length;

    public static string Substr(object? s, int start, int? length = null)
    {
        var str = S(s);
        if (start < 0)
        {
            start = Math.Max(0, str.Length + start);
        }
        if (start >= str.Length)
        {
            return "";
        }
        var len = length ?? str.Length - start;
        if (len < 0)
        {
            len = Math.Max(0, str.Length - start + len);
        }

        return str.Substring(start, Math.Min(len, str.Length - start));
    }

    public static List<object?> StrSplit(object? s, int length = 1)
    {
        var str = S(s);
        var parts = new List<object?>();
        for (var i = 0; i < str.Length; i += length)
        {
            parts.Add(str.Substring(i, Math.Min(length, str.Length - i)));
        }

        return parts;
    }

    public static bool StrContains(object? haystack, object? needle) => S(haystack).Contains(S(needle), StringComparison.Ordinal);

    public static bool StrStartsWith(object? haystack, object? needle) => S(haystack).StartsWith(S(needle), StringComparison.Ordinal);

    public static bool StrEndsWith(object? haystack, object? needle) => S(haystack).EndsWith(S(needle), StringComparison.Ordinal);

    public static string StrReplace(object? search, object? replace, object? subject)
    {
        var result = S(subject);
        if (search is IEnumerable sl && search is not string)
        {
            var searches = sl.Cast<object?>().ToList();
            var replaces = replace is IEnumerable rl && replace is not string ? rl.Cast<object?>().ToList() : null;
            for (var i = 0; i < searches.Count; i++)
            {
                var r = replaces != null ? (i < replaces.Count ? S(replaces[i]) : "") : S(replace);
                result = result.Replace(S(searches[i]), r);
            }

            return result;
        }

        return result.Replace(S(search), S(replace));
    }

    public static string PregReplace(string pattern, object? replacement, object? subject)
    {
        return Regex.Replace(S(subject), ToDotNetPattern(pattern), S(replacement));
    }

    public static int PregMatch(string pattern, object? subject)
    {
        return Regex.IsMatch(S(subject), ToDotNetPattern(pattern)) ? 1 : 0;
    }

    private static string ToDotNetPattern(string php)
    {
        var delim = php[0];
        var end = php.LastIndexOf(delim);
        var body = php.Substring(1, end - 1);
        var flags = php.Substring(end + 1);
        var prefix = "";
        if (flags.Contains('i')) prefix += "(?i)";
        if (flags.Contains('m')) prefix += "(?m)";
        if (flags.Contains('s')) prefix += "(?s)";

        return prefix + body;
    }

    public static string Implode(object? glue, object? pieces = null)
    {
        if (pieces == null && glue is IEnumerable only && glue is not string)
        {
            return string.Join("", only.Cast<object?>().Select(S));
        }
        var items = pieces is IDictionary d ? d.Values.Cast<object?>() : (pieces as IEnumerable ?? Array.Empty<object?>()).Cast<object?>();

        return string.Join(S(glue), items.Select(S));
    }

    public static List<object?> Explode(string delimiter, object? s)
    {
        return S(s).Split(delimiter).Cast<object?>().ToList();
    }

    public static bool InArray(object? needle, object? haystack, bool strict = false)
    {
        var items = haystack is IDictionary d ? d.Values.Cast<object?>() : (haystack as IEnumerable ?? Array.Empty<object?>()).Cast<object?>();

        return items.Any(x => strict ? Blade.Same(x, needle) : Blade.Eq(x, needle));
    }

    public static List<object?> ArrayKeys(object? source)
    {
        if (source is IDictionary d)
        {
            return d.Keys.Cast<object?>().ToList();
        }

        return Enumerable.Range(0, Blade.Count(source)).Cast<object?>().ToList();
    }

    public static List<object?> ArrayValues(object? source) => Blade.Each(source).Cast<object?>().ToList();

    public static dynamic ArrayFilter(object? source, object? fn = null)
    {
        if (source is IDictionary dict)
        {
            var result = new Dictionary<object, object?>();
            foreach (DictionaryEntry de in dict)
            {
                if (fn is Func<dynamic, dynamic> f ? Blade.Truthy(f(de.Value)) : Blade.Truthy(de.Value))
                {
                    result[de.Key] = de.Value;
                }
            }

            return result;
        }

        return Blade.Each(source).Where(x => fn is Func<dynamic, dynamic> f ? Blade.Truthy(f(x)) : Blade.Truthy(x)).Cast<object?>().ToList();
    }

    private static Func<dynamic, dynamic> Callable(object? fn)
    {
        if (fn is Func<dynamic, dynamic> f)
        {
            return f;
        }

        return S(fn).ToLowerInvariant() switch
        {
            "trim" => x => Trim((object?)x),
            "strtolower" => x => Strtolower((object?)x),
            "strtoupper" => x => Strtoupper((object?)x),
            "ucfirst" => x => Ucfirst((object?)x),
            "intval" => x => Intval((object?)x),
            "floatval" => x => Floatval((object?)x),
            "strlen" => x => Strlen((object?)x),
            _ => x => (object?)x,
        };
    }

    public static List<object?> ArrayMap(object? fn, object? source)
    {
        var f = Callable(fn);

        return Blade.Each(source).Select(x => (object?)f(x)).ToList();
    }

    public static List<object?> ArrayMerge(params object?[] arrays)
    {
        return arrays.SelectMany(a => Blade.Each(a).Cast<object?>()).ToList();
    }

    public static List<object?> ArrayColumn(object? source, string key)
    {
        return Blade.Each(source).Select(x => Blade.Get(x, key)).ToList();
    }

    public static double ArraySum(object? source) => Blade.Each(source).Sum(x => D(x));

    public static bool ArrayKeyExists(object? key, object? source)
    {
        return source is IDictionary d ? d.Contains(key!) : (key is int i && i >= 0 && i < Blade.Count(source));
    }

    public static List<object?> ArrayUnique(object? source) => Blade.Each(source).Cast<object?>().Distinct().ToList();

    public static bool IsArray(object? v) => v is IEnumerable && v is not string;

    public static bool IsString(object? v) => v is string;

    public static bool IsNumeric(object? v) => Blade.IsNumber(v) || (v is string s && double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out _));

    public static bool IsNull(object? v) => v == null;

    public static string Gmdate(string format, object? timestamp = null)
    {
        var ts = timestamp == null ? DateTimeOffset.UtcNow.ToUnixTimeSeconds() : (long)D(timestamp);

        return DateTimeOffset.FromUnixTimeSeconds(ts).UtcDateTime.Format(format);
    }

    public static string Date(string format, object? timestamp = null)
    {
        var ts = timestamp == null ? DateTimeOffset.Now.ToUnixTimeSeconds() : (long)D(timestamp);

        return DateTimeOffset.FromUnixTimeSeconds(ts).LocalDateTime.Format(format);
    }

    public static string Basename(object? path) => System.IO.Path.GetFileName(S(path));

    public static string StrPad(object? s, int length, string pad = " ", int type = 1)
    {
        var str = S(s);
        if (str.Length >= length)
        {
            return str;
        }

        return type == 0 ? str.PadLeft(length, pad[0]) : str.PadRight(length, pad[0]);
    }

    public static string Sprintf(string format, params object?[] args)
    {
        var i = 0;

        return Regex.Replace(format, @"%(\d*)(?:\.(\d+))?([sdf%])", m =>
        {
            if (m.Groups[3].Value == "%")
            {
                return "%";
            }
            var arg = i < args.Length ? args[i++] : null;

            return m.Groups[3].Value switch
            {
                "d" => Blade.ToInt(arg).ToString(),
                "f" => D(arg).ToString("F" + (m.Groups[2].Success ? m.Groups[2].Value : "6"), CultureInfo.InvariantCulture),
                _ => S(arg),
            };
        });
    }

    public static string JsonEncode(object? v) => System.Text.Json.JsonSerializer.Serialize(v);

    public static string Htmlspecialchars(object? s) => System.Net.WebUtility.HtmlEncode(S(s));

    public static string Nl2br(object? s) => Nl2br(S(s));

    public static string MbStrtoupper(object? s) => S(s).ToUpperInvariant();

    public static string MbSubstr(object? s, int start, int? length = null) => Substr(s, start, length);

    public static int MbStrlen(object? s) => S(s).Length;

    public static List<object?> Range(int start, int end)
    {
        var list = new List<object?>();
        if (start <= end)
        {
            for (var i = start; i <= end; i++) list.Add(i);
        }
        else
        {
            for (var i = start; i >= end; i--) list.Add(i);
        }

        return list;
    }

    public static string Uniqid() => Guid.NewGuid().ToString("N").Substring(0, 13);

    public static object? Strtotime(object? s) => new DateTimeOffset(DateTime.Parse(S(s), CultureInfo.InvariantCulture)).ToUnixTimeSeconds();

    public static string RawUrlencode(object? s) => Uri.EscapeDataString(S(s));

    public static string Urlencode(object? s) => Uri.EscapeDataString(S(s));

    public static bool FileExists(object? p) => File.Exists(S(p));
}
