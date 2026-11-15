using System.Collections.Concurrent;

namespace Fixora.Support.Http;

public static class RateLimiter
{
    private class Entry
    {
        public int Attempts { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    private static readonly ConcurrentDictionary<string, Entry> Store = new();

    private static Entry? Live(string key)
    {
        if (Store.TryGetValue(key, out var e))
        {
            if (e.ExpiresAt > DateTime.UtcNow)
            {
                return e;
            }
            Store.TryRemove(key, out _);
        }

        return null;
    }

    public static bool TooManyAttempts(string key, int maxAttempts)
    {
        var e = Live(key);

        return e != null && e.Attempts >= maxAttempts;
    }

    public static int Hit(string key, int decaySeconds = 60)
    {
        var e = Live(key);
        if (e == null)
        {
            e = new Entry { Attempts = 0, ExpiresAt = DateTime.UtcNow.AddSeconds(decaySeconds) };
            Store[key] = e;
        }
        e.Attempts++;

        return e.Attempts;
    }

    public static int Attempts(string key)
    {
        return Live(key)?.Attempts ?? 0;
    }

    public static int AvailableIn(string key)
    {
        var e = Live(key);

        return e == null ? 0 : Math.Max(0, (int)Math.Ceiling((e.ExpiresAt - DateTime.UtcNow).TotalSeconds));
    }

    public static void Clear(string key)
    {
        Store.TryRemove(key, out _);
    }
}
