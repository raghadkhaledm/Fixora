namespace Fixora.Support.Services.Reports;

public class OperationsReport
{
    public List<LabelCount> ByStatus { get; set; } = new();
    public List<OperationsTypeRow> ByType { get; set; } = new();
    public int Total { get; set; }
    public int Express { get; set; }
    public double Fulfilment { get; set; }
    public double DeclineRate { get; set; }
    public double? AvgAccept { get; set; }
    public double? AvgArrive { get; set; }
    public DisputeStats Disputes { get; set; } = new();
}
