namespace Fixora.Support.Services.Payments;

public class CardInfo
{
    public string Kind { get; set; } = "";
    public string? Number { get; set; }
    public string? Cvv { get; set; }
    public string Label { get; set; } = "";
}
