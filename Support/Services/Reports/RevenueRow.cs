namespace Fixora.Support.Services.Reports;

public class RevenueRow
{
    public string Label { get; set; } = "";
    public int Jobs { get; set; }
    public double Fees { get; set; }
    public double Express { get; set; }
    public double Revenue { get; set; }
    public double Gmv { get; set; }
    public double Discounts { get; set; }
}
