namespace Fixora.Support;

public class SummaryEstimate
{
    public List<List<object?>> Lines { get; set; } = new();
    public string TotLabel { get; set; } = "";
    public double Total { get; set; }
}
