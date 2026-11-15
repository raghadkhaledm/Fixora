namespace Fixora.Support;

public class SummaryData
{
    public string[] Tag { get; set; } = new string[0];
    public string TypeIcon { get; set; } = "";
    public string? Service { get; set; }
    public string? TypeLabel { get; set; }
    public string TypeRowIcon { get; set; } = "";
    public string? When { get; set; }
    public string? Address { get; set; }
    public string? Photos { get; set; }
    public string? Technician { get; set; }
    public double Rate { get; set; } = FixoraConfig.Current.CommissionRate;
    public SummaryEstimate? Est { get; set; }
}
