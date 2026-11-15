namespace Fixora.Support.Services;

public class PaymentResult
{
    public bool Ok { get; set; }
    public string? Reason { get; set; }
    public int Earned { get; set; }
}
