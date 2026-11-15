using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Fixora.Support.Authentication;
using Fixora.Support.Http;
using Fixora.Support.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;

namespace Fixora.Support.Views;

public static class Blade
{
    private static readonly ConcurrentDictionary<(Type, string), MemberInfo?> MemberCache = new();

    public static string Route(string name, object? values = null)
    {
        if (values is DynamicBag bag)
        {
            values = bag.ToDictionary();
        }

        return UrlHelperFactoryAccessor.RouteUrl(name, values);
    }

    public static string Asset(string path)
    {
        return AppPaths.Asset(path);
    }

    public static string Url(string path)
    {
        return "/" + path.TrimStart('/');
    }

    public static dynamic Config(string key, object? fallback = null)
    {
        var configured = ConfigObject(key);
        if (configured != null)
        {
            return configured;
        }

        object? value = key switch
        {
            "fixora.whatsapp" => FixoraConfig.Current.Whatsapp,
            "fixora.commission_rate" => FixoraConfig.Current.CommissionRate,
            "fixora.express_fee" => FixoraConfig.Current.ExpressFee,
            "fixora.days_ahead" => FixoraConfig.Current.DaysAhead,
            "fixora.cash_otp_minutes" => FixoraConfig.Current.CashOtpMinutes,
            "fixora.cash_otp_attempts" => FixoraConfig.Current.CashOtpAttempts,
            "fixora.dispute_days" => FixoraConfig.Current.DisputeDays,
            "fixora.login_pause_minutes" => FixoraConfig.Current.LoginPauseMinutes,
            "fixora.login_max_attempts" => FixoraConfig.Current.LoginMaxAttempts,
            "fixora.verify_resend_seconds" => FixoraConfig.Current.VerifyResendSeconds,
            "fixora.verify_code_minutes" => FixoraConfig.Current.VerifyCodeMinutes,
            "fixora.login_code_minutes" => FixoraConfig.Current.LoginCodeMinutes,
            "app.name" => "Fixora",
            _ => fallback,
        };

        return value!;
    }

    public static object? ConfigObject(string key)
    {
        return key switch
        {
            "fixora.tiers" => new OrderedMap(FixoraConfig.Current.Tiers.Select(k => ((object?)k.Key, (object?)k.Value)).ToArray()),
            "fixora.slots" => FixoraConfig.Current.Slots.Cast<object?>().ToList(),
            "fixora.problem_types" => FixoraConfig.Current.ProblemTypes.Cast<object?>().ToList(),
            "fixora.categories" => FixoraConfig.Current.Categories.Cast<object?>().ToList(),
            "fixora.units" => FixoraConfig.Current.Units.Cast<object?>().ToList(),
            "fixora.cities" => new OrderedMap(FixoraConfig.Current.Cities.Select(c => ((object?)c.Key, (object?)new OrderedMap(c.Value.Select(d => ((object?)d.Key, (object?)d.Value.Cast<object?>().ToList())).ToArray()))).ToArray()),
            "fixora.levels" => new OrderedMap(FixoraConfig.Current.Levels.Select(l => ((object?)l.Key, (object?)l.Value)).ToArray()),
            "fixora.ava_owner" => FixoraConfig.Current.AvaOwner.Select(a => (object?)a.Cast<object?>().ToList()).ToList(),
            "fixora.ava_tech" => FixoraConfig.Current.AvaTech.Select(a => (object?)a.Cast<object?>().ToList()).ToList(),
            _ when key.StartsWith("fixora.cities.") => CityConfig(key.Substring("fixora.cities.".Length)),
            _ => null,
        };
    }

    private static object? CityConfig(string path)
    {
        var parts = path.Split('.', 2);
        if (!FixoraConfig.Current.Cities.TryGetValue(parts[0], out var districts))
        {
            return null;
        }
        if (parts.Length == 1)
        {
            return new OrderedMap(districts.Select(d => ((object?)d.Key, (object?)d.Value.Cast<object?>().ToList())).ToArray());
        }

        return districts.TryGetValue(parts[1], out var point) ? point.Cast<object?>().ToList() : null;
    }

    public static HtmlString Csrf()
    {
        var antiforgery = Current.Context.RequestServices.GetRequiredService<IAntiforgery>();
        var tokens = antiforgery.GetAndStoreTokens(Current.Context);

        return new HtmlString("<input type=\"hidden\" name=\"" + tokens.FormFieldName + "\" value=\"" + tokens.RequestToken + "\">");
    }

    public static string CsrfToken()
    {
        var antiforgery = Current.Context.RequestServices.GetRequiredService<IAntiforgery>();

        return antiforgery.GetAndStoreTokens(Current.Context).RequestToken ?? "";
    }

    public static HtmlString Method(object? method)
    {
        return new HtmlString("<input type=\"hidden\" name=\"_method\" value=\"" + (method?.ToString() ?? "POST").ToUpperInvariant() + "\">");
    }

    public static string E(object? value)
    {
        return System.Net.WebUtility.HtmlEncode(ToStr(value));
    }

    public static string Json(object? value)
    {
        return JsonSerializer.Serialize(value);
    }

    public static string ClassAttr(object? value)
    {
        var parts = new List<string>();
        if (value is IDictionary d)
        {
            foreach (DictionaryEntry de in d)
            {
                if (de.Key is string k && Truthy(de.Value))
                {
                    parts.Add(k);
                }
                else if (de.Key is not string && de.Value != null)
                {
                    parts.Add(ToStr(de.Value));
                }
            }
        }
        else if (value is IEnumerable e && value is not string)
        {
            parts.AddRange(e.Cast<object?>().Select(ToStr));
        }

        return "class=\"" + string.Join(" ", parts) + "\"";
    }

    public static string StyleAttr(object? value)
    {
        var parts = new List<string>();
        if (value is IDictionary d)
        {
            foreach (DictionaryEntry de in d)
            {
                parts.Add(ToStr(de.Key));
            }
        }
        else if (value is IEnumerable e && value is not string)
        {
            parts.AddRange(e.Cast<object?>().Select(ToStr));
        }

        return "style=\"" + string.Join(";", parts) + "\"";
    }

    public static string ViewPath(object? dotted)
    {
        return "~/Views/" + ToStr(dotted).Replace('.', '/') + ".cshtml";
    }

    public static T? Session<T>(string key)
    {
        var td = Current.TempData();
        if (td.Peek(key) is string s)
        {
            try
            {
                return JsonSerializer.Deserialize<T>(s);
            }
            catch (JsonException)
            {
                return default;
            }
        }

        return SessionStore.Get<T>(key);
    }

    public static bool SessionHas(object? key)
    {
        var k = ToStr(key);

        return Current.TempData().Peek(k) != null || SessionStore.Has(k);
    }

    public static object? SessionGet(object? key, object? fallback = null)
    {
        return SessionValue(ToStr(key), fallback);
    }

    public static object? SessionPull(object? key, object? fallback = null)
    {
        return SessionValue(ToStr(key), fallback);
    }

    public static object? SessionValue(string? key = null, object? fallback = null)
    {
        if (key == null)
        {
            return new SessionBag();
        }

        var td = Current.TempData();
        if (td.Peek(key) is string s)
        {
            try
            {
                using var doc = JsonDocument.Parse(s);

                return FromJson(doc.RootElement.Clone());
            }
            catch (JsonException)
            {
                return s;
            }
        }
        var stored = Current.Session.GetString(key);
        if (stored != null)
        {
            try
            {
                using var doc = JsonDocument.Parse(stored);

                return FromJson(doc.RootElement.Clone());
            }
            catch (JsonException)
            {
                return stored;
            }
        }

        return fallback;
    }

    public static object? FromJson(JsonElement e)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.String:
                return e.GetString();
            case JsonValueKind.Number:
                return e.TryGetInt64(out var l) ? l : e.GetDouble();
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Object:
                var d = new Dictionary<object, object?>();
                foreach (var p in e.EnumerateObject())
                {
                    d[p.Name] = FromJson(p.Value);
                }

                return d;
            case JsonValueKind.Array:
                return e.EnumerateArray().Select(FromJson).ToList();
            default:
                return null;
        }
    }

    public static string? Old(string key, object? fallback = null)
    {
        var old = SessionValue("old") as IDictionary;
        if (old != null && old.Contains(key))
        {
            return old[key]?.ToString();
        }

        return fallback?.ToString();
    }

    public static bool HasOld(string key)
    {
        return SessionValue("old") is IDictionary old && old.Contains(key);
    }

    public static ErrorBag Errors
    {
        get
        {
            var map = new Dictionary<string, List<string>>();
            if (SessionValue("errors") is IDictionary raw)
            {
                foreach (DictionaryEntry de in raw)
                {
                    var list = new List<string>();
                    if (de.Value is IEnumerable items && de.Value is not string)
                    {
                        foreach (var i in items)
                        {
                            list.Add(i?.ToString() ?? "");
                        }
                    }
                    map[de.Key.ToString() ?? ""] = list;
                }
            }

            return new ErrorBag(map);
        }
    }

    public static object? Composed(string name)
    {
        var items = Current.Context.Items;
        if (!items.ContainsKey("fx.composed"))
        {
            var role = Current.RouteIs("tech.*") ? "technician" : (Current.RouteIs("admin.*") ? "admin" : "homeowner");
            var user = Auth.Guard(role).User();
            var feed = user != null ? Current.Service<NotificationFeed>().For(user, role) : (new List<NotificationItem>(), false);
            items["fx.composed"] = new Dictionary<string, object?>
            {
                ["fxRole"] = role,
                ["fxUser"] = user,
                ["fxNotes"] = feed.Item1,
                ["fxUnread"] = feed.Item2,
            };
        }

        return ((Dictionary<string, object?>)items["fx.composed"]!).GetValueOrDefault(name);
    }

    public static dynamic Request(string? key = null, object? fallback = null)
    {
        var bag = new RequestBag();
        if (key == null)
        {
            return bag;
        }

        return (object?)bag.Input(key) ?? fallback!;
    }

    public static AuthFacade AuthManager(string? guard = null)
    {
        return new AuthFacade(guard);
    }

    public static T App<T>() where T : notnull
    {
        return Current.Context.RequestServices.GetRequiredService<T>();
    }

    public static EloquentQuery<T> Query<T>() where T : class
    {
        return new EloquentQuery<T>(Current.Db().Set<T>());
    }

    public static void SessionPut(object? key, object? value)
    {
        SessionStore.Put(ToStr(key), value);
    }

    public static void SessionFlash(object? key, object? value)
    {
        SessionStore.Flash(ToStr(key), value);
    }

    public static Coll Collect(object? items = null)
    {
        return Views.Coll.From(items);
    }

    public static Coll Coll(object? source)
    {
        return Views.Coll.From(source);
    }

    public static Carbon? Dt(object? value)
    {
        return value == null ? null : Carbon.Of(value);
    }

    public static Carbon CarbonParse(object? value)
    {
        return Carbon.Of(value);
    }

    public static string StrAfter(object? subject, string search)
    {
        var s = ToStr(subject);
        var i = s.IndexOf(search, StringComparison.Ordinal);

        return i < 0 ? s : s.Substring(i + search.Length);
    }

    public static string StrBetween(object? subject, string from, string to)
    {
        var s = ToStr(subject);
        var a = s.IndexOf(from, StringComparison.Ordinal);
        if (a < 0)
        {
            return s;
        }
        a += from.Length;
        var b = s.IndexOf(to, a, StringComparison.Ordinal);

        return b < 0 ? s : s.Substring(a, b - a);
    }

    public static bool StrStartsWith(object? subject, object? needles)
    {
        var s = ToStr(subject);
        if (needles is IEnumerable list && needles is not string)
        {
            return list.Cast<object?>().Any(n => s.StartsWith(ToStr(n), StringComparison.Ordinal));
        }

        return s.StartsWith(ToStr(needles), StringComparison.Ordinal);
    }

    public static string StrLimit(object? subject, int limit = 100, string end = "...")
    {
        var s = ToStr(subject);

        return s.Length <= limit ? s : s.Substring(0, limit).TrimEnd() + end;
    }

    public static string StrSlug(object? subject)
    {
        return Php.Slug(ToStr(subject));
    }

    public static string StrUpper(object? subject) => ToStr(subject).ToUpperInvariant();

    public static string StrLower(object? subject) => ToStr(subject).ToLowerInvariant();

    public static void Abort(int code)
    {
        throw new InvalidOperationException("abort " + code);
    }

    public static object? Optional(object? value) => value;

    public static T Tap<T>(T value, object? callback) => value;

    public static object? DataGet(object? target, string path, object? fallback = null)
    {
        object? current = target;
        foreach (var segment in path.Split('.'))
        {
            current = Get(current, segment);
            if (current == null)
            {
                return fallback;
            }
        }

        return current;
    }

    public static bool Blank(object? v) => !Truthy(v) && !(v is bool) && !(v is int i && i == 0);

    public static bool Filled(object? v) => !Blank(v);

    public static object? Value(object? v) => v;

    public static void Echo(object? v)
    {
    }

    public static dynamic Destructure(object? v) => v!;

    public static int Compare(object? a, object? b)
    {
        if (a == null && b == null)
        {
            return 0;
        }
        if (a == null)
        {
            return -1;
        }
        if (b == null)
        {
            return 1;
        }
        if (IsNumber(a) && IsNumber(b))
        {
            return Convert.ToDouble(a, CultureInfo.InvariantCulture).CompareTo(Convert.ToDouble(b, CultureInfo.InvariantCulture));
        }
        if (a is DateTime da && b is DateTime db)
        {
            return da.CompareTo(db);
        }

        return string.Compare(ToStr(a), ToStr(b), StringComparison.Ordinal);
    }

    public static bool IsNumber(object? v)
    {
        return v is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }

    public static dynamic Get(object? obj, string name)
    {
        if (obj == null)
        {
            return null;
        }
        if (obj is DynamicBag bag)
        {
            return bag.Lookup(name);
        }
        if (obj is AttributeBag ab)
        {
            return ab.Get(name);
        }
        if (obj is IDictionary dict)
        {
            if (dict.Contains(name))
            {
                return dict[name];
            }
            var norm = DynamicBag.Normalize(name);
            foreach (DictionaryEntry de in dict)
            {
                if (de.Key is string k && DynamicBag.Normalize(k) == norm)
                {
                    return de.Value;
                }
            }

            return null;
        }
        if (obj is JsonElement je)
        {
            return je.ValueKind == JsonValueKind.Object && je.TryGetProperty(name, out var v) ? FromJson(v) : null;
        }

        var type = obj.GetType();
        var member = MemberCache.GetOrAdd((type, name), key =>
        {
            var normalized = DynamicBag.Normalize(key.Item2);
            foreach (var p in key.Item1.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length == 0 && DynamicBag.Normalize(p.Name) == normalized)
                {
                    return p;
                }
            }
            foreach (var m in key.Item1.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.GetParameters().Length == 0 && DynamicBag.Normalize(m.Name) == normalized)
                {
                    return m;
                }
            }
            foreach (var f in key.Item1.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (DynamicBag.Normalize(f.Name) == normalized)
                {
                    return f;
                }
            }

            return null;
        });

        return member switch
        {
            PropertyInfo p => p.GetValue(obj),
            MethodInfo m => m.Invoke(obj, null),
            FieldInfo f => f.GetValue(obj),
            _ => null,
        };
    }

    public static dynamic At(object? obj, object? index)
    {
        if (obj == null)
        {
            return null;
        }
        if (index is string s)
        {
            return Get(obj, s);
        }
        if (obj is IDictionary dict)
        {
            if (index != null && dict.Contains(index))
            {
                return dict[index];
            }
            if (index != null)
            {
                foreach (DictionaryEntry de in dict)
                {
                    if (Eq(de.Key, index))
                    {
                        return de.Value;
                    }
                }
            }

            return null;
        }
        if (obj is IList list && index != null)
        {
            var i = Convert.ToInt32(index, CultureInfo.InvariantCulture);

            return i >= 0 && i < list.Count ? list[i] : null;
        }
        if (obj is IEnumerable e && index != null)
        {
            return e.Cast<object?>().ElementAtOrDefault(Convert.ToInt32(index, CultureInfo.InvariantCulture));
        }
        if (obj is string str && index != null)
        {
            var i = Convert.ToInt32(index, CultureInfo.InvariantCulture);

            return i >= 0 && i < str.Length ? str[i].ToString() : null;
        }

        return null;
    }

    public static object? Set(object? obj, object? index, object? value)
    {
        if (obj is IDictionary dict && index != null)
        {
            dict[index] = value;
        }
        else if (obj is IList list && index is int i && i < list.Count)
        {
            list[i] = value;
        }

        return value;
    }

    public static dynamic Prop(object? model, string name, object? fallback = null)
    {
        if (model is DynamicBag bag)
        {
            return bag.TryLookup(name, out var v) ? v! : fallback!;
        }
        var got = Get(model, name);

        return got ?? fallback!;
    }

    public static DynamicBag Props(params (string, object?)[] pairs)
    {
        var bag = new DynamicBag();
        foreach (var (k, v) in pairs)
        {
            bag.Set(k, v);
        }

        return bag;
    }

    public static AttributeBag Attributes(object? model, string[] propNames)
    {
        var skip = propNames.Select(DynamicBag.Normalize).ToHashSet();
        skip.Add("slot");
        if (model is DynamicBag bag)
        {
            return new AttributeBag(bag.Where(kv => !skip.Contains(DynamicBag.Normalize(kv.Key))));
        }

        return new AttributeBag();
    }

    public static DynamicBag Merge(object? parent, object? extra, object? locals)
    {
        var bag = new DynamicBag();
        CopyInto(bag, parent);
        CopyInto(bag, locals);
        CopyInto(bag, extra);

        return bag;
    }

    private static void CopyInto(DynamicBag bag, object? source)
    {
        switch (source)
        {
            case null:
                return;
            case DynamicBag other:
                foreach (var kv in other)
                {
                    bag.Set(kv.Key, kv.Value);
                }
                return;
            case IDictionary dict:
                foreach (DictionaryEntry de in dict)
                {
                    bag.Set(de.Key.ToString() ?? "", de.Value);
                }
                return;
            default:
                foreach (var p in source.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (p.GetIndexParameters().Length == 0)
                    {
                        bag.Set(p.Name, p.GetValue(source));
                    }
                }
                return;
        }
    }

    public static bool Truthy(object? v)
    {
        switch (v)
        {
            case null:
                return false;
            case bool b:
                return b;
            case string s:
                return s != "" && s != "0";
            case int i:
                return i != 0;
            case long l:
                return l != 0;
            case double d:
                return d != 0;
            case decimal m:
                return m != 0;
            case float f:
                return f != 0;
            case Coll c:
                return c.Count() > 0;
            case IDictionary dict:
                return dict.Count > 0;
            case ICollection col:
                return col.Count > 0;
            case DynamicBag bag:
                return bag.Keys().Any();
            case IEnumerable e:
                return e.GetEnumerator().MoveNext();
            default:
                return true;
        }
    }

    public static bool Eq(object? a, object? b)
    {
        if (a == null && b == null)
        {
            return true;
        }
        if (a == null || b == null)
        {
            if (a is string sa) { return sa == "" && b == null; }
            if (b is string sb) { return sb == "" && a == null; }
            if (a is bool ba) { return !ba && b == null; }
            if (b is bool bb) { return !bb && a == null; }

            return (a != null && IsNumber(a) && Convert.ToDouble(a, CultureInfo.InvariantCulture) == 0) || (b != null && IsNumber(b) && Convert.ToDouble(b, CultureInfo.InvariantCulture) == 0);
        }
        if (a is bool x && b is bool y)
        {
            return x == y;
        }
        if (a is bool || b is bool)
        {
            return Truthy(a) == Truthy(b);
        }
        if (IsNumber(a) && IsNumber(b))
        {
            return Convert.ToDouble(a, CultureInfo.InvariantCulture) == Convert.ToDouble(b, CultureInfo.InvariantCulture);
        }
        if (IsNumber(a) && b is string bs && double.TryParse(bs, NumberStyles.Any, CultureInfo.InvariantCulture, out var nb))
        {
            return Convert.ToDouble(a, CultureInfo.InvariantCulture) == nb;
        }
        if (IsNumber(b) && a is string asr && double.TryParse(asr, NumberStyles.Any, CultureInfo.InvariantCulture, out var na))
        {
            return Convert.ToDouble(b, CultureInfo.InvariantCulture) == na;
        }
        if (a is DateTime da && b is DateTime db)
        {
            return da == db;
        }

        return ToStr(a) == ToStr(b);
    }

    public static bool Same(object? a, object? b)
    {
        if (a == null || b == null)
        {
            return a == null && b == null;
        }
        if (IsNumber(a) && IsNumber(b))
        {
            var ai = a is int or long or short or byte;
            var bi = b is int or long or short or byte;

            return ai == bi && Convert.ToDouble(a, CultureInfo.InvariantCulture) == Convert.ToDouble(b, CultureInfo.InvariantCulture);
        }
        if (a is string sa && b is string sb)
        {
            return sa == sb;
        }

        return a.Equals(b);
    }

    public static dynamic Or(object? a, object? b)
    {
        return (Truthy(a) ? a : b)!;
    }

    public static string Cat(params object?[] parts)
    {
        var sb = new StringBuilder();
        foreach (var p in parts)
        {
            sb.Append(ToStr(p));
        }

        return sb.ToString();
    }

    public static string ToStr(object? v)
    {
        return v switch
        {
            null => "",
            bool b => b ? "1" : "",
            string s => s,
            double d => d.ToString("0.################", CultureInfo.InvariantCulture),
            float f => f.ToString("0.########", CultureInfo.InvariantCulture),
            decimal m => m.ToString("0.################", CultureInfo.InvariantCulture),
            DateTime dt => dt.Format("Y-m-d H:i:s"),
            IFormattable fm => fm.ToString(null, CultureInfo.InvariantCulture),
            _ => v.ToString() ?? "",
        };
    }

    public static int ToInt(object? v)
    {
        return v switch
        {
            null => 0,
            bool b => b ? 1 : 0,
            int i => i,
            long l => (int)l,
            double d => (int)d,
            decimal m => (int)m,
            string s => int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : (double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? (int)f : 0),
            _ => Convert.ToInt32(v, CultureInfo.InvariantCulture),
        };
    }

    public static double ToDouble(object? v)
    {
        return v switch
        {
            null => 0,
            bool b => b ? 1 : 0,
            string s => double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0,
            _ => Convert.ToDouble(v, CultureInfo.InvariantCulture),
        };
    }

    public static dynamic ToArray(object? v)
    {
        if (v == null)
        {
            return new List<object?>();
        }
        if (v is IDictionary)
        {
            return v;
        }
        if (v is IEnumerable e && v is not string && v is not IDictionary)
        {
            return e.Cast<object?>().ToList();
        }

        return new List<object?> { v };
    }

    public static List<object?> List(params object?[] items)
    {
        return items.ToList();
    }

    public static OrderedMap Map(params (object? Key, object? Value)[] pairs)
    {
        return new OrderedMap(pairs);
    }

    public static List<object?> Elements(dynamic paginator)
    {
        int last = paginator.LastPage();
        int current = paginator.CurrentPage();
        var pages = new List<int>();
        if (last < 13)
        {
            pages.AddRange(Enumerable.Range(1, last));
        }
        else
        {
            pages.AddRange(new[] { 1, 2 });
            pages.AddRange(Enumerable.Range(Math.Max(3, current - 3), 7).Where(p => p <= last - 2));
            pages.AddRange(new[] { last - 1, last });
            pages = pages.Distinct().OrderBy(p => p).ToList();
        }

        var elements = new List<object?>();
        var run = new OrderedMap();
        var previous = 0;
        foreach (var page in pages)
        {
            if (previous != 0 && page != previous + 1)
            {
                elements.Add(run);
                elements.Add("...");
                run = new OrderedMap();
            }
            run[page] = paginator.Url(page);
            previous = page;
        }
        elements.Add(run);

        return elements;
    }

    public static IEnumerable<dynamic> Each(object? source)
    {
        if (source == null)
        {
            yield break;
        }
        if (source is IDictionary dict)
        {
            foreach (DictionaryEntry de in dict)
            {
                yield return de.Value!;
            }
            yield break;
        }
        if (source is string)
        {
            yield break;
        }
        if (source is IEnumerable e)
        {
            foreach (var item in e)
            {
                yield return item!;
            }
        }
    }

    public static IEnumerable<(dynamic Key, dynamic Value)> Pairs(object? source)
    {
        if (source == null)
        {
            yield break;
        }
        if (source is IDictionary dict)
        {
            foreach (DictionaryEntry de in dict)
            {
                yield return (de.Key, de.Value!);
            }
            yield break;
        }
        if (source is IEnumerable e)
        {
            var i = 0;
            foreach (var item in e)
            {
                yield return (i++, item!);
            }
        }
    }

    public static int Count(object? source)
    {
        switch (source)
        {
            case null:
                return 0;
            case string s:
                return s.Length;
            case ICollection c:
                return c.Count;
            case Coll coll:
                return coll.Count();
            case IEnumerable e:
                return e.Cast<object?>().Count();
            default:
                return 1;
        }
    }
}
