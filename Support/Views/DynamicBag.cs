using System.Collections;
using System.Dynamic;

namespace Fixora.Support.Views;

public class DynamicBag : DynamicObject, IEnumerable<KeyValuePair<string, object?>>
{
    private readonly Dictionary<string, object?> _values = new();
    private readonly Dictionary<string, string> _index = new();

    public DynamicBag()
    {
    }

    public DynamicBag(Dictionary<string, object?> values)
    {
        foreach (var kv in values)
        {
            Set(kv.Key, kv.Value);
        }
    }

    public static string Normalize(string name)
    {
        return name.Replace("-", "").Replace("_", "").ToLowerInvariant();
    }

    public void Set(string key, object? value)
    {
        _values[key] = value;
        _index[Normalize(key)] = key;
    }

    public bool Has(string key)
    {
        return _index.ContainsKey(Normalize(key));
    }

    public bool TryLookup(string key, out object? value)
    {
        if (_index.TryGetValue(Normalize(key), out var original))
        {
            value = _values[original];

            return true;
        }
        value = null;

        return false;
    }

    public object? Lookup(string key)
    {
        TryLookup(key, out var value);

        return value;
    }

    public IEnumerable<string> Keys()
    {
        return _values.Keys;
    }

    public override bool TryGetMember(GetMemberBinder binder, out object? result)
    {
        TryLookup(binder.Name, out result);

        return true;
    }

    public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object? result)
    {
        result = null;
        if (indexes.Length == 1 && indexes[0] is string key)
        {
            TryLookup(key, out result);

            return true;
        }

        return false;
    }

    public Dictionary<string, object?> ToDictionary()
    {
        return new Dictionary<string, object?>(_values);
    }

    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator()
    {
        return _values.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
