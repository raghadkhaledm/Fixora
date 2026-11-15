namespace Fixora.Support.Services.Reports;

public class RevenueReport
{
    public List<RevenueRow> Rows { get; set; } = new();
    public List<RevenueTypeRow> ByType { get; set; } = new();
    public List<RevenueMethodRow> ByMethod { get; set; } = new();
    public RevenueTotals Totals { get; set; } = new();
}
