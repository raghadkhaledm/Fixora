using System.Text;
using Microsoft.AspNetCore.Html;

namespace Fixora.Support.Views;

public class AttributeBag : IHtmlContent
{
    private readonly List<KeyValuePair<string, object?>> _items = new();

    public AttributeBag()
    {
    }

    public AttributeBag(IEnumerable<KeyValuePair<string, object?>> items)
    {
        _items.AddRange(items);
    }

    public AttributeBag Merge(object? defaults)
    {
        var merged = new AttributeBag();
        var pairs = new List<KeyValuePair<string, object?>>();
        if (defaults is System.Collections.IDictionary dict)
        {
            foreach (System.Collections.DictionaryEntry de in dict)
            {
                pairs.Add(new KeyValuePair<string, object?>(de.Key?.ToString() ?? "", de.Value));
            }
        }
        foreach (var d in pairs)
        {
            var existing = _items.FirstOrDefault(i => i.Key == d.Key);
            if (d.Key == "class" && existing.Key != null)
            {
                merged._items.Add(new KeyValuePair<string, object?>("class", (d.Value?.ToString() + " " + existing.Value?.ToString()).Trim()));
            }
            else if (existing.Key != null)
            {
                merged._items.Add(existing);
            }
            else
            {
                merged._items.Add(d);
            }
        }
        foreach (var i in _items)
        {
            if (!pairs.Any(p => p.Key == i.Key))
            {
                merged._items.Add(i);
            }
        }

        return merged;
    }

    public AttributeBag Class(object? classes)
    {
        return Merge(new Dictionary<object, object?> { { "class", classes } });
    }

    public object? Get(string key, object? fallback = null)
    {
        var found = _items.FirstOrDefault(i => i.Key == key);

        return found.Key != null ? found.Value : fallback;
    }

    public bool Has(string key)
    {
        return _items.Any(i => i.Key == key);
    }

    public AttributeBag Only(params string[] keys)
    {
        return new AttributeBag(_items.Where(i => keys.Contains(i.Key)));
    }

    public AttributeBag Except(params string[] keys)
    {
        return new AttributeBag(_items.Where(i => !keys.Contains(i.Key)));
    }

    public void WriteTo(TextWriter writer, System.Text.Encodings.Web.HtmlEncoder encoder)
    {
        writer.Write(ToString());
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        foreach (var i in _items)
        {
            if (i.Value == null || (i.Value is bool b && !b))
            {
                continue;
            }
            sb.Append(' ').Append(i.Key);
            if (!(i.Value is bool))
            {
                sb.Append("=\"").Append(System.Net.WebUtility.HtmlEncode(Blade.ToStr(i.Value))).Append('"');
            }
        }

        return sb.ToString().TrimStart();
    }
}
