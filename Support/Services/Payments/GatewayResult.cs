namespace Fixora.Support.Services.Payments;

public class GatewayResult
{
    public bool Ok { get; set; }
    public string? Ref { get; set; }
    public string? Reason { get; set; }
}
