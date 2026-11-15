using Fixora.Data;
using Fixora.Models;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class CashOtpService
{
    private readonly AppDbContext _db;
    private readonly SmsService _sms;
    private readonly LoyaltyService _loyalty;

    public CashOtpService(AppDbContext db, SmsService sms, LoyaltyService loyalty)
    {
        _db = db;
        _sms = sms;
        _loyalty = loyalty;
    }

    public string Issue(Invoice inv, bool quiet = false)
    {
        var code = Php.StrPadLeft(Php.RandomInt(0, 999999).ToString(), 6, "0");
        inv.Payment_Method = "Cash";
        inv.Cash_OTP_Code = code;
        inv.OTP_Expires_At = Clock.Now().AddMinutes(FixoraConfig.Current.CashOtpMinutes);
        inv.OTP_Attempts = 0;
        inv.Card_Label = null;
        _db.SaveChanges();
        var text = $"Fixora: Your cash payment code for {inv.Ref} is {code}. Give it to the technician only after you pay SAR " + Php.NumberFormat(inv.Total_Amount, 2) + ". It expires in 10 minutes.";
        var phone = inv.Booking!.Homeowner!.Phone_Number;
        if (quiet)
        {
            _sms.SendQuiet(phone, text);
        }
        else
        {
            _sms.Send(phone, text);
        }

        return code;
    }

    public string Confirm(Invoice invoice, string code, ref int? left)
    {
        using var tx = _db.Database.BeginTransaction();
        var id = invoice.Invoice_ID;
        var inv = _db.Invoices.FromSqlInterpolated($"SELECT * FROM Invoice WITH (UPDLOCK, ROWLOCK) WHERE Invoice_ID = {id}").AsTracking().First();
        var max = FixoraConfig.Current.CashOtpAttempts;
        if (inv.IsPaid())
        {
            return "ok";
        }
        if (string.IsNullOrEmpty(inv.Cash_OTP_Code) || inv.Payment_Method != "Cash")
        {
            return "none";
        }
        if (inv.OTP_Attempts >= max)
        {
            return "locked";
        }
        if (inv.OTP_Expires_At.HasValue && inv.OTP_Expires_At.Value.Lt(Clock.Now()))
        {
            return "expired";
        }
        if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(inv.Cash_OTP_Code),
                System.Text.Encoding.UTF8.GetBytes(code)))
        {
            inv.OTP_Attempts = Math.Min(max, inv.OTP_Attempts + 1);
            _db.SaveChanges();
            tx.Commit();
            left = max - inv.OTP_Attempts;

            return left > 0 ? "wrong" : "locked";
        }
        inv.Payment_Status = "Paid";
        inv.Paid_At = Clock.Now();
        _db.SaveChanges();
        _db.Load(inv, "booking.homeowner", "booking.technician");
        var earned = _loyalty.OnPaid(inv);
        _sms.SendQuiet(inv.Booking!.Homeowner!.Phone_Number, "Fixora: Cash payment of SAR " + Php.NumberFormat(inv.Total_Amount, 2) + $" for {inv.Ref} confirmed." + (earned > 0 ? $" +{earned} points." : ""));
        tx.Commit();

        return "ok";
    }
}
