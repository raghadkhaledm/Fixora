namespace Fixora.Support.Services;

public class CodeEntry
{
    public string Hash { get; set; } = "";
    public long Expires { get; set; }
    public long Sent { get; set; }
    public int Tries { get; set; }
}
