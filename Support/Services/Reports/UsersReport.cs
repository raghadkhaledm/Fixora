namespace Fixora.Support.Services.Reports;

public class UsersReport
{
    public List<UsersRow> Rows { get; set; } = new();
    public int NewOwners { get; set; }
    public int NewTechs { get; set; }
    public int ActiveOwners { get; set; }
    public int UnverifiedPhones { get; set; }
    public List<LabelCount> Onboarding { get; set; } = new();
    public int Available { get; set; }
    public int Verified { get; set; }
    public List<LabelCount> ByCity { get; set; } = new();
    public double AvgRating { get; set; }
}
