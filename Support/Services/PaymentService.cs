using Fixora.Data;
using Fixora.Models;
using Fixora.Support.Services.Payments;

namespace Fixora.Support.Services;

public class PaymentService
{
    private readonly AppDbContext _db;
    private readonly PaymentGateway _gateway;
    private readonly LoyaltyService _loyalty;
    private readonly SmsService _sms;

    public PaymentService(AppDbContext db, PaymentGateway gateway, LoyaltyService loyalty, SmsService sms)
    {
        _db = db;
        _gateway = gateway;
        _loyalty = loyalty;
        _sms = sms;
    }

    public PaymentResult PayOnline(Invoice inv, string method, string label, CardInfo card)
    {
        var res = _gateway.Charge(inv.Total_Amount, card, inv.Ref);
        if (!res.Ok)
        {
            return new PaymentResult { Ok = false, Reason = res.Reason, Earned = 0 };
        }
        int earned;
        using (var tx = _db.Database.BeginTransaction())
        {
            inv.Payment_Status = "Paid";
            inv.Payment_Method = method;
            inv.Card_Label = label;
            inv.Transaction_Ref = res.Ref;
            inv.Paid_At = Clock.Now();
            inv.Cash_OTP_Code = null;
            inv.OTP_Expires_At = null;
            inv.OTP_Attempts = 0;
            _db.SaveChanges();
            earned = _loyalty.OnPaid(inv);
            tx.Commit();
        }
        _sms.SendQuiet(inv.Booking!.Homeowner!.Phone_Number, "Fixora: SAR " + Php.NumberFormat(inv.Total_Amount, 2) + $" paid for {inv.Ref} with {label}." + (earned > 0 ? $" +{earned} points." : ""));

        return new PaymentResult { Ok = true, Reason = null, Earned = earned };
    }

    public string? Refund(Invoice inv, double amount)
    {
        if (inv.Payment_Method == "Cash" || string.IsNullOrEmpty(inv.Transaction_Ref))
        {
            return null;
        }

        return _gateway.Refund(inv.Transaction_Ref, amount).Ref;
    }

    public static string[] SavedCard(string? label)
    {
        var parts = (label ?? "").Split(" · ");
        var shortLabel = parts.Length > 0 ? parts[0] : "";

        return new[] { shortLabel.StartsWith("Mada") ? "Mada" : "Card", shortLabel, parts.Length > 1 ? parts[1] : "" };
    }

    public static string Brand(string number)
    {
        if (number.StartsWith("4"))
        {
            return "Visa";
        }
        if (number.StartsWith("5") || number.StartsWith("2"))
        {
            return "Mastercard";
        }

        return "Mada";
    }
}
