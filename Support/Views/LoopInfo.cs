namespace Fixora.Support.Views;

public class LoopInfo
{
    private int _index = -1;

    public LoopInfo(int count)
    {
        Count = count;
    }

    public int Count { get; }

    public LoopInfo? Parent { get; set; }

    public int Index => _index;

    public int Iteration => _index + 1;

    public int Remaining => Count - Iteration;

    public bool First => _index == 0;

    public bool Last => _index == Count - 1;

    public bool Even => Iteration % 2 == 0;

    public bool Odd => Iteration % 2 == 1;

    public LoopInfo Next()
    {
        _index++;

        return this;
    }
}
