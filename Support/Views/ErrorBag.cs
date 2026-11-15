namespace Fixora.Support.Views;

public class ErrorBag
{
    private readonly Dictionary<string, List<string>> _errors;

    public ErrorBag(Dictionary<string, List<string>> errors)
    {
        _errors = errors;
    }

    public bool Has(string key)
    {
        return _errors.ContainsKey(key) && _errors[key].Count > 0;
    }

    public bool HasAny(params object?[] keys)
    {
        return keys.SelectMany(k => k is System.Collections.IEnumerable e && k is not string ? e.Cast<object?>() : new[] { k }).Any(k => Has(k?.ToString() ?? ""));
    }

    public string First(string? key = null)
    {
        if (key == null)
        {
            return _errors.Values.SelectMany(v => v).FirstOrDefault() ?? "";
        }

        return Has(key) ? _errors[key][0] : "";
    }

    public bool Any()
    {
        return _errors.Values.Any(v => v.Count > 0);
    }

    public int Count()
    {
        return _errors.Values.Sum(v => v.Count);
    }

    public List<string> All()
    {
        return _errors.Values.SelectMany(v => v).ToList();
    }

    public List<string> Get(string key)
    {
        return _errors.TryGetValue(key, out var list) ? list : new List<string>();
    }

    public Dictionary<string, List<string>> Messages()
    {
        return _errors;
    }

    public List<string> Keys()
    {
        return _errors.Keys.ToList();
    }
}
