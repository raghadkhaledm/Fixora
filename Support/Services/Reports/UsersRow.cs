namespace Fixora.Support.Services.Reports;

public class UsersRow
{
    public string Label { get; set; } = "";
    public int Owners { get; set; }
    public int Techs { get; set; }
    public int Reviews { get; set; }
    public double? Rating { get; set; }
}
