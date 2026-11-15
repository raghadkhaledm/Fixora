using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Fixora.Support.Services.Payments;

public class FakeGateway : PaymentGateway
{
    private readonly ILogger<FakeGateway> _log;

    public FakeGateway(ILogger<FakeGateway> log)
    {
        _log = log;
    }

    public GatewayResult Charge(double amount, CardInfo card, string reference)
    {
        Thread.Sleep(1200);
        var number = Regex.Replace(card.Number ?? "", @"\D", "");
        var cvv = card.Cvv ?? "";
        if (card.Kind == "card" && number.EndsWith("0002"))
        {
            return new GatewayResult { Ok = false, Ref = null, Reason = "insufficient funds" };
        }
        if (cvv == "000")
        {
            return new GatewayResult { Ok = false, Ref = null, Reason = "insufficient funds" };
        }
        var txn = "TXN-" + Clock.Now().Format("ymdHis") + "-" + Php.Random(6).ToUpperInvariant();
        _log.LogInformation("FakeGateway charge {Reference} SAR {Amount} → {Ref}", reference, amount, txn);

        return new GatewayResult { Ok = true, Ref = txn, Reason = null };
    }

    public GatewayResult Refund(string transactionRef, double amount)
    {
        var rfd = "RFD-" + Clock.Now().Format("ymdHis") + "-" + Php.Random(4).ToUpperInvariant();
        _log.LogInformation("FakeGateway refund {TransactionRef} SAR {Amount} → {Ref}", transactionRef, amount, rfd);

        return new GatewayResult { Ok = true, Ref = rfd };
    }
}
