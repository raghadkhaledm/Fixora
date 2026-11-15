using System.Collections;

namespace Fixora.Support.Views;

public class Coll : IEnumerable<object?>
{
    private readonly List<object?> _items;

    public Coll(IEnumerable<object?> items)
    {
        _items = items.ToList();
    }

    public static Coll From(object? source)
    {
        if (source is Coll c)
        {
            return c;
        }
        if (source == null)
        {
            return new Coll(new List<object?>());
        }
        if (source is string)
        {
            return new Coll(new List<object?> { source });
        }
        if (source is IDictionary dict)
        {
            var values = new List<object?>();
            foreach (DictionaryEntry de in dict)
            {
                values.Add(de.Value);
            }

            return new Coll(values);
        }
        if (source is IEnumerable e)
        {
            return new Coll(e.Cast<object?>());
        }

        return new Coll(new List<object?> { source });
    }

    private static Func<dynamic, dynamic>? Fn(object? o) => o as Func<dynamic, dynamic>;

    private static object? Pick(object? item, object? key)
    {
        return key is Func<dynamic, dynamic> f ? f(item) : (key is string s ? Blade.Get(item, s) : item);
    }

    public int Count() => _items.Count;

    public bool IsEmpty() => _items.Count == 0;

    public bool IsNotEmpty() => _items.Count > 0;

    public bool Has(object? key)
    {
        return key is int i ? i >= 0 && i < _items.Count : _items.Any(x => Blade.Eq(x, key));
    }

    public double Sum(object? selector = null)
    {
        return _items.Sum(x => Convert.ToDouble(Pick(x, selector) ?? 0, System.Globalization.CultureInfo.InvariantCulture));
    }

    public object? Max(object? selector = null)
    {
        return _items.Count == 0 ? null : _items.Select(x => Pick(x, selector)).Max(v => Convert.ToDouble(v ?? 0, System.Globalization.CultureInfo.InvariantCulture));
    }

    public object? Min(object? selector = null)
    {
        return _items.Count == 0 ? null : _items.Select(x => Pick(x, selector)).Min(v => Convert.ToDouble(v ?? 0, System.Globalization.CultureInfo.InvariantCulture));
    }

    public object? Avg(object? selector = null)
    {
        return _items.Count == 0 ? null : _items.Average(x => Convert.ToDouble(Pick(x, selector) ?? 0, System.Globalization.CultureInfo.InvariantCulture));
    }

    public object? First(object? predicate = null)
    {
        if (predicate is Func<dynamic, dynamic> f)
        {
            return _items.FirstOrDefault(x => Blade.Truthy(f(x)));
        }

        return _items.FirstOrDefault();
    }

    public object? Last(object? predicate = null)
    {
        if (predicate is Func<dynamic, dynamic> f)
        {
            return _items.LastOrDefault(x => Blade.Truthy(f(x)));
        }

        return _items.LastOrDefault();
    }

    public object? FirstWhere(string key, object? value = null)
    {
        return _items.FirstOrDefault(x => Blade.Eq(Blade.Get(x, key), value));
    }

    public Coll Where(object? keyOrFn, object? opOrValue = null, object? value = null)
    {
        if (keyOrFn is Func<dynamic, dynamic> f)
        {
            return new Coll(_items.Where(x => Blade.Truthy(f(x))));
        }
        var key = keyOrFn as string ?? "";
        if (value == null && !(opOrValue is string op && (op == "!=" || op == "<>" || op == ">" || op == "<" || op == ">=" || op == "<=" || op == "=")))
        {
            return new Coll(_items.Where(x => Blade.Eq(Blade.Get(x, key), opOrValue)));
        }

        var oper = opOrValue as string ?? "=";

        return new Coll(_items.Where(x =>
        {
            var v = Blade.Get(x, key);

            return oper switch
            {
                "!=" or "<>" => !Blade.Eq(v, value),
                ">" => Blade.Compare(v, value) > 0,
                "<" => Blade.Compare(v, value) < 0,
                ">=" => Blade.Compare(v, value) >= 0,
                "<=" => Blade.Compare(v, value) <= 0,
                _ => Blade.Eq(v, value),
            };
        }));
    }

    public Coll WhereIn(string key, object? values)
    {
        var set = Coll.From(values).ToList();

        return new Coll(_items.Where(x => set.Any(s => Blade.Eq(Blade.Get(x, key), s))));
    }

    public Coll WhereNotNull(string key)
    {
        return new Coll(_items.Where(x => Blade.Get(x, key) != null));
    }

    public Coll Filter(object? fn = null)
    {
        if (fn is Func<dynamic, dynamic> f)
        {
            return new Coll(_items.Where(x => Blade.Truthy(f(x))));
        }

        return new Coll(_items.Where(x => Blade.Truthy(x)));
    }

    public Coll Reject(object? fn)
    {
        var f = (Func<dynamic, dynamic>)fn!;

        return new Coll(_items.Where(x => !Blade.Truthy(f(x))));
    }

    public Coll Map(object? fn)
    {
        var f = (Func<dynamic, dynamic>)fn!;

        return new Coll(_items.Select(x => (object?)f(x)));
    }

    public Coll Pluck(string key, string? by = null)
    {
        return new Coll(_items.Select(x => Blade.Get(x, key)));
    }

    public Coll Take(int n)
    {
        return new Coll(n >= 0 ? _items.Take(n) : _items.TakeLast(-n));
    }

    public Coll Skip(int n) => new Coll(_items.Skip(n));

    public Coll Values() => new Coll(_items);

    public Coll Keys() => new Coll(Enumerable.Range(0, _items.Count).Cast<object?>());

    public Coll Reverse() => new Coll(Enumerable.Reverse(_items));

    public Coll Unique(object? key = null) => new Coll(_items.GroupBy(x => Pick(x, key)?.ToString()).Select(g => g.First()));

    public Coll SortBy(object? key) => new Coll(_items.OrderBy(x => Pick(x, key), Comparer<object?>.Create((a, b) => Blade.Compare(a, b))));

    public Coll SortByDesc(object? key) => new Coll(_items.OrderByDescending(x => Pick(x, key), Comparer<object?>.Create((a, b) => Blade.Compare(a, b))));

    public Coll GroupBy(object? key)
    {
        var groups = _items.GroupBy(x => Pick(x, key)?.ToString() ?? "").Select(g => (object?)new Coll(g));

        return new Coll(groups);
    }

    public bool Contains(object? needle, object? value = null)
    {
        if (needle is Func<dynamic, dynamic> f)
        {
            return _items.Any(x => Blade.Truthy(f(x)));
        }
        if (value != null && needle is string key)
        {
            return _items.Any(x => Blade.Eq(Blade.Get(x, key), value));
        }

        return _items.Any(x => Blade.Eq(x, needle));
    }

    public string Implode(string glue, string? key = null)
    {
        return string.Join(glue, _items.Select(x => Blade.ToStr(key == null ? x : Blade.Get(x, key))));
    }

    public string Join(string glue) => Implode(glue);

    public object? Reduce(object? fn, object? initial = null)
    {
        var f = (Func<dynamic, dynamic, dynamic>)fn!;
        object? acc = initial;
        foreach (var x in _items)
        {
            acc = f(acc, x);
        }

        return acc;
    }

    public Coll Each(object? fn)
    {
        var f = (Func<dynamic, dynamic>)fn!;
        foreach (var x in _items)
        {
            f(x);
        }

        return this;
    }

    public Coll Put(object? key, object? value)
    {
        return this;
    }

    public object? Get(object? key, object? fallback = null)
    {
        if (key is int i && i >= 0 && i < _items.Count)
        {
            return _items[i];
        }

        return fallback;
    }

    public Coll Merge(object? other) => new Coll(_items.Concat(Coll.From(other)));

    public Coll Push(object? item)
    {
        _items.Add(item);

        return this;
    }

    public Coll Slice(int offset, int? length = null) => new Coll(length.HasValue ? _items.Skip(offset).Take(length.Value) : _items.Skip(offset));

    public Coll Chunk(int size) => new Coll(_items.Chunk(size).Select(c => (object?)new Coll(c)));

    public Coll Flatten() => new Coll(_items.SelectMany(x => x is IEnumerable e && x is not string ? e.Cast<object?>() : new[] { x }));

    public object? Search(object? needle) => _items.FindIndex(x => Blade.Eq(x, needle)) is var i && i >= 0 ? i : false;

    public bool Every(object? fn) => _items.All(x => Blade.Truthy(((Func<dynamic, dynamic>)fn!)(x)));

    public List<object?> ToArray() => _items.ToList();

    public List<object?> All() => _items.ToList();

    public List<object?> ToList() => _items.ToList();

    public IEnumerator<object?> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
