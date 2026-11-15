namespace Fixora.Support.Services;

public class SearchResult
{
    public List<TechnicianRow> Rows { get; set; } = new();
    public int Busy { get; set; }
    public int ZoneTotal { get; set; }
    public int? Best { get; set; }
}
