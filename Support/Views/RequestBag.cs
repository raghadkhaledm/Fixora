using Fixora.Support.Http;

namespace Fixora.Support.Views;

public class RequestBag
{
    public bool RouteIs(params string[] patterns) => Current.RouteIs(patterns);

    public bool Is(params string[] patterns) => Current.Is(patterns);

    public string? Query(string? key = null, string? fallback = null)
    {
        if (key == null)
        {
            return Current.Request.QueryString.Value;
        }

        return Current.Request.Query.TryGetValue(key, out var v) ? v.ToString() : fallback;
    }

    public string? Input(string key, string? fallback = null)
    {
        if (Current.Request.HasFormContentType && Current.Request.Form.TryGetValue(key, out var f))
        {
            return f.ToString();
        }

        return Query(key, fallback);
    }

    public bool Has(string key) => Current.Request.Query.ContainsKey(key) || (Current.Request.HasFormContentType && Current.Request.Form.ContainsKey(key));

    public bool Filled(string key) => !string.IsNullOrEmpty(Input(key));

    public int Integer(string key, int fallback = 0) => int.TryParse(Input(key), out var n) ? n : fallback;

    public bool Boolean(string key)
    {
        var v = Input(key);

        return v == "1" || v == "true" || v == "on" || v == "yes";
    }

    public string Path() => Current.Request.Path.Value?.Trim('/') ?? "";

    public string Url() => Current.Request.Scheme + "://" + Current.Request.Host + Current.Request.Path;

    public string FullUrl() => Url() + Current.Request.QueryString;

    public string Ip() => Current.Ip();

    public string Method() => Current.Request.Method;

    public Dictionary<string, string> All() => Current.Request.Query.ToDictionary(kv => kv.Key, kv => kv.Value.ToString());
}
