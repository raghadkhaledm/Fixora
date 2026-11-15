namespace Fixora.Support.Collections;

public class IntCountMap : Dictionary<int, int>
{
    public IntCountMap()
    {
    }

    public IntCountMap(IDictionary<int, int> source) : base(source)
    {
    }

    public new int this[int key]
    {
        get => TryGetValue(key, out var v) ? v : 0;
        set => base[key] = value;
    }

    public int Sum()
    {
        return Values.Sum();
    }
}
