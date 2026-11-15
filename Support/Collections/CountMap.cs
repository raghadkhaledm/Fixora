namespace Fixora.Support.Collections;

public class CountMap : Dictionary<string, int>
{
    public CountMap()
    {
    }

    public CountMap(IDictionary<string, int> source) : base(source)
    {
    }

    public new int this[string key]
    {
        get => TryGetValue(key, out var v) ? v : 0;
        set => base[key] = value;
    }

    public int Sum()
    {
        return Values.Sum();
    }
}
