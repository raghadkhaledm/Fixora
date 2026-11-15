using Fixora.Models;

namespace Fixora.Support;

public class SummaryExtra
{
    public Models.Service? Service { get; set; }
    public int? Qty { get; set; }
    public string? Type { get; set; }
    public int BadPhotos { get; set; }
}
