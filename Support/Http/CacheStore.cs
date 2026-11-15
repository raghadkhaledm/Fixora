using Microsoft.Extensions.Caching.Memory;

namespace Fixora.Support.Http;

public static class CacheStore
{
    private static IMemoryCache? _cache;

    public static void Configure(IMemoryCache cache)
    {
        _cache = cache;
    }

    private static IMemoryCache Cache => _cache ?? throw new InvalidOperationException("Cache is not configured.");

    public static T? Get<T>(string key, T? fallback = default)
    {
        return Cache.TryGetValue(key, out var value) && value is T typed ? typed : fallback;
    }

    public static bool Has(string key)
    {
        return Cache.TryGetValue(key, out _);
    }

    public static void Put(string key, object value, TimeSpan ttl)
    {
        Cache.Set(key, value, ttl);
    }

    public static void Forget(string key)
    {
        Cache.Remove(key);
    }
}
