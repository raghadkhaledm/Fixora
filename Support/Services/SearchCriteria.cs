namespace Fixora.Support.Services;

public class SearchCriteria
{
    public Models.Service Service { get; set; } = null!;
    public string District { get; set; } = "";
    public string City { get; set; } = "";
    public double Lat { get; set; }
    public double Lng { get; set; }
    public string Type { get; set; } = "Express";
    public DateTime? When { get; set; }
    public bool Available { get; set; } = true;
    public double? Rating { get; set; }
    public double? Km { get; set; }
    public string Sort { get; set; } = "nearest";
    public List<int> Exclude { get; set; } = new();
    public int? Booking { get; set; }
}
