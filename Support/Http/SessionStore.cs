using System.Text.Json;

namespace Fixora.Support.Http;

public static class SessionStore
{
    public static T? Get<T>(string key, T? fallback = default)
    {
        var raw = Current.Session.GetString(key);
        if (raw == null)
        {
            return fallback;
        }

        return JsonSerializer.Deserialize<T>(raw);
    }

    public static string? GetString(string key)
    {
        return Get<string>(key);
    }

    public static void Put(string key, object? value)
    {
        Current.Session.SetString(key, JsonSerializer.Serialize(value));
    }

    public static bool Has(string key)
    {
        return Current.Session.GetString(key) != null;
    }

    public static void Forget(string key)
    {
        Current.Session.Remove(key);
    }

    public static T? Pull<T>(string key, T? fallback = default)
    {
        var value = Get(key, fallback);
        Forget(key);

        return value;
    }

    public static void Flash(string key, object? value)
    {
        Current.TempData()[key] = JsonSerializer.Serialize(value);
    }

    public static T? Flashed<T>(string key)
    {
        var td = Current.TempData();
        if (td.TryGetValue(key, out var raw) && raw is string s)
        {
            return JsonSerializer.Deserialize<T>(s);
        }

        return default;
    }

    public static void Invalidate()
    {
        Current.Session.Clear();
    }

    public static void Regenerate()
    {
        var keys = Current.Session.Keys.ToList();
        var copy = keys.ToDictionary(k => k, k => Current.Session.GetString(k));
        Current.Session.Clear();
        foreach (var kv in copy)
        {
            if (kv.Value != null)
            {
                Current.Session.SetString(kv.Key, kv.Value);
            }
        }
    }

    public static void RegenerateToken()
    {
    }
}
