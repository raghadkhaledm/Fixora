using System.Collections;
using System.Globalization;

namespace Fixora.Support.Views;

public class OrderedMap : IDictionary
{
    private readonly List<DictionaryEntry> _entries = new();

    public OrderedMap()
    {
    }

    public OrderedMap(params (object? Key, object? Value)[] pairs)
    {
        foreach (var (k, v) in pairs)
        {
            this[k!] = v;
        }
    }

    private static object NormalizeKey(object? key)
    {
        switch (key)
        {
            case null:
                return "";
            case string s:
                return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n.ToString(CultureInfo.InvariantCulture) == s ? n : s;
            case int i:
                return (long)i;
            case bool b:
                return b ? 1L : 0L;
            default:
                return key;
        }
    }

    private int IndexOf(object? key)
    {
        var norm = NormalizeKey(key);

        return _entries.FindIndex(e => Equals(NormalizeKey(e.Key), norm));
    }

    public object? this[object key]
    {
        get
        {
            var i = IndexOf(key);

            return i >= 0 ? _entries[i].Value : null;
        }
        set
        {
            var i = IndexOf(key);
            var stored = NormalizeKey(key);
            if (i >= 0)
            {
                _entries[i] = new DictionaryEntry(_entries[i].Key, value);
            }
            else
            {
                _entries.Add(new DictionaryEntry(stored, value));
            }
        }
    }

    public ICollection Keys => _entries.Select(e => e.Key).ToList();

    public ICollection Values => _entries.Select(e => e.Value).ToList();

    public bool IsReadOnly => false;

    public bool IsFixedSize => false;

    public int Count => _entries.Count;

    public object SyncRoot => this;

    public bool IsSynchronized => false;

    public void Add(object key, object? value)
    {
        this[key] = value;
    }

    public void Clear()
    {
        _entries.Clear();
    }

    public bool Contains(object key)
    {
        return IndexOf(key) >= 0;
    }

    public void CopyTo(Array array, int index)
    {
        ((ICollection)_entries).CopyTo(array, index);
    }

    public IDictionaryEnumerator GetEnumerator()
    {
        return new Enumerator(_entries);
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void Remove(object key)
    {
        var i = IndexOf(key);
        if (i >= 0)
        {
            _entries.RemoveAt(i);
        }
    }

    private class Enumerator : IDictionaryEnumerator
    {
        private readonly List<DictionaryEntry> _items;
        private int _index = -1;

        public Enumerator(List<DictionaryEntry> items)
        {
            _items = items;
        }

        public DictionaryEntry Entry => _items[_index];

        public object Key => Entry.Key;

        public object? Value => Entry.Value;

        public object Current => Entry;

        public bool MoveNext()
        {
            _index++;

            return _index < _items.Count;
        }

        public void Reset()
        {
            _index = -1;
        }
    }
}
