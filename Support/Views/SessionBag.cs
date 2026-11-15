using Fixora.Support.Http;

namespace Fixora.Support.Views;

public class SessionBag
{
    public bool Has(object? key) => Blade.SessionHas(key);

    public object? Get(object? key, object? fallback = null) => Blade.SessionGet(key, fallback);

    public object? Pull(object? key, object? fallback = null) => Blade.SessionPull(key, fallback);

    public string Id() => Current.SessionId();

    public Dictionary<string, object?> All() => new();
}
