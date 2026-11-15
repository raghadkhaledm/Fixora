namespace Fixora.Support.Services;

public class NotificationItem
{
    public string Icon { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime? At { get; set; }
    public string Url { get; set; } = "";
    public bool New { get; set; }
}
