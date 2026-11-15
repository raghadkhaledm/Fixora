using Fixora.Data;
using Fixora.Models;

namespace Fixora.Support.Services;

public class DisputeService
{
    private readonly AppDbContext _db;
    private readonly PaymentService _payments;
    private readonly LoyaltyService _loyalty;
    private readonly SmsService _sms;

    public DisputeService(AppDbContext db, PaymentService payments, LoyaltyService loyalty, SmsService sms)
    {
        _db = db;
        _payments = payments;
        _loyalty = loyalty;
        _sms = sms;
    }

    public bool CanOpen(Invoice inv)
    {
        return inv.IsPaid() && !_db.DisputeTickets.Any(d => d.Booking_ID == inv.Booking_ID)
            && inv.Paid_At!.Value > Clock.Now().AddDays(-FixoraConfig.Current.DisputeDays);
    }

    public void Take(DisputeTicket d, Admin a)
    {
        d.Admin_ID = a.Admin_ID;
        d.Ticket_Status = "Under Review";
        _db.SaveChanges();
    }

    public DisputeOutcome Decide(DisputeTicket d, Admin a, string decision, double? refund, string note)
    {
        using var tx = _db.Database.BeginTransaction();
        _db.Load(d, "booking.invoice", "booking.homeowner");
        var inv = d.Booking!.Invoice!;
        var outcome = new DisputeOutcome { Refund = 0.0, Reversed = 0, Ref = null };
        d.Admin_ID = d.Admin_ID ?? a.Admin_ID;
        d.Resolution_Note = note;
        d.Resolved_At = Clock.Now();
        if (decision == "Resolved")
        {
            var amount = Php.Round(Math.Min(refund ?? 0, inv.Total_Amount), 2);
            d.Ticket_Status = "Resolved";
            d.Refund_Amount = amount;
            if (amount > 0)
            {
                inv.Payment_Status = amount >= inv.Total_Amount ? "Refunded" : "Partially Refunded";
                _db.SaveChanges();
                outcome.Ref = _payments.Refund(inv, amount);
                outcome.Reversed = _loyalty.Reverse(inv, amount);
            }
            outcome.Refund = amount;
        }
        else
        {
            d.Ticket_Status = "Rejected";
        }
        _db.SaveChanges();
        _sms.SendQuiet(d.Booking.Homeowner!.Phone_Number, $"Fixora: Your report {d.Ref} was {d.Ticket_Status}." + (outcome.Refund > 0 ? " Refund SAR " + Php.NumberFormat(outcome.Refund, 2) + "." : ""));
        tx.Commit();

        return outcome;
    }
}
