using Fixora.Data;
using Fixora.Models;
using Fixora.Models.Concerns;
using Fixora.Support.Http;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class NotificationFeed
{
    private readonly AppDbContext _db;

    public NotificationFeed(AppDbContext db)
    {
        _db = db;
    }

    private static string Route(string name, object? values = null)
    {
        return UrlHelperFactoryAccessor.RouteUrl(name, values);
    }

    public (List<NotificationItem> Items, bool Unread) For(FixoraAccount user, string role)
    {
        var items = role switch
        {
            "homeowner" => Homeowner((HomeOwner)user),
            "technician" => Technician((Technician)user),
            _ => Admin(),
        };
        var now = Clock.Now();
        var list = items
            .Where(i => i.At != null && i.At.Value <= now)
            .OrderByDescending(i => new DateTimeOffset(i.At!.Value).ToUnixTimeSeconds())
            .Take(12)
            .ToList();

        var seenRaw = SessionStore.Get<string>("fx_seen_" + role);
        DateTime? seen = !string.IsNullOrEmpty(seenRaw) ? DateTime.Parse(seenRaw) : null;
        foreach (var i in list)
        {
            i.New = seen == null || i.At!.Value > seen.Value;
        }

        return (list, list.Any(i => i.New));
    }

    private List<NotificationItem> Homeowner(HomeOwner o)
    {
        var output = new List<NotificationItem>();
        var bookings = _db.Bookings
            .Include(b => b.Technician)
            .Include(b => b.Items).ThenInclude(i => i.Service)
            .Include(b => b.Invoice)
            .Include(b => b.Dispute)
            .Where(b => b.Home_owner_ID == o.Home_owner_ID)
            .OrderByDescending(b => b.Created_At)
            .Take(15)
            .ToList();
        foreach (var b in bookings)
        {
            var url = Route("bookings.show", new { booking = b.Booking_ID });
            var t = b.Technician?.First_Name ?? "The technician";
            output.Add(new NotificationItem { Icon = "bi-send", Text = $"Request {b.Ref} sent to {t}", At = b.Created_At, Url = url });
            if (b.Accepted_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-check2-circle", Text = $"{t} accepted {b.Ref}", At = b.Accepted_At, Url = url });
            }
            if (b.On_The_Way_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-truck", Text = $"{t} is on the way · {b.ServiceName()}", At = b.On_The_Way_At, Url = url });
            }
            if (b.Completed_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-house-check", Text = $"{b.ServiceName()} completed · {b.Ref}", At = b.Completed_At, Url = url });
            }
            if (b.Status == "Rejected")
            {
                output.Add(new NotificationItem { Icon = "bi-x-circle", Text = $"{t} declined {b.Ref}. Send it to another technician.", At = b.Accepted_At ?? b.Created_At, Url = url });
            }
            if (b.Cancelled_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-calendar-x", Text = $"{b.Ref} was cancelled", At = b.Cancelled_At, Url = url });
            }
            var i = b.Invoice;
            if (i != null)
            {
                var invoiceUrl = Route("invoices.show", new { invoice = i.Invoice_ID });
                output.Add(new NotificationItem { Icon = "bi-receipt", Text = $"Invoice {i.Ref} is ready · SAR " + Php.NumberFormat(i.Total_Amount, 2), At = i.Issued_At, Url = invoiceUrl });
                if (i.Paid_At.HasValue)
                {
                    output.Add(new NotificationItem { Icon = "bi-check2-all", Text = $"Payment received for {i.Ref}", At = i.Paid_At, Url = invoiceUrl });
                }
            }
            var d = b.Dispute;
            if (d != null && d.Resolved_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-flag", Text = $"Your report on {b.Ref} was {d.Ticket_Status}", At = d.Resolved_At, Url = Route("disputes.show", new { ticket = d.Ticket_ID }) });
            }
        }

        return output;
    }

    private List<NotificationItem> Technician(Technician t)
    {
        var output = new List<NotificationItem>();
        if (t.Verified_At.HasValue)
        {
            output.Add(new NotificationItem { Icon = "bi-patch-check", Text = "Your profile was approved by a Fixora admin", At = t.Verified_At, Url = Route("tech.profile") });
        }
        var bookings = _db.Bookings
            .Include(b => b.Homeowner)
            .Include(b => b.Items).ThenInclude(i => i.Service)
            .Include(b => b.Invoice)
            .Where(b => b.Technician_ID == t.Technician_ID)
            .OrderByDescending(b => b.Created_At)
            .Take(15)
            .ToList();
        foreach (var b in bookings)
        {
            var url = Route("tech.job", new { booking = b.Booking_ID });
            var h = b.Homeowner?.First_Name ?? "A homeowner";
            if (b.Status == "Pending")
            {
                output.Add(new NotificationItem { Icon = "bi-bell", Text = $"New {b.Booking_Type} request · {b.ServiceName()} · {b.Service_District}", At = b.Created_At, Url = url });
            }
            if (b.Cancelled_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-calendar-x", Text = $"{h} cancelled {b.Ref}", At = b.Cancelled_At, Url = url });
            }
            var i = b.Invoice;
            if (i != null && i.Paid_At.HasValue)
            {
                output.Add(new NotificationItem { Icon = "bi-cash-coin", Text = $"{i.Ref} paid · SAR " + Php.NumberFormat(i.Total_Amount, 2) + $" · {i.Payment_Method}", At = i.Paid_At, Url = url });
            }
            if (i != null && !i.Paid_At.HasValue && i.Payment_Method == "Cash" && !string.IsNullOrEmpty(i.Cash_OTP_Code))
            {
                output.Add(new NotificationItem
                {
                    Icon = "bi-123",
                    Text = $"{h} chose cash for {i.Ref}. Collect and enter the code.",
                    At = i.OTP_Expires_At?.AddMinutes(-FixoraConfig.Current.CashOtpMinutes),
                    Url = Route("tech.collect", new { booking = b.Booking_ID }),
                });
            }
        }

        return output;
    }

    private List<NotificationItem> Admin()
    {
        var output = new List<NotificationItem>();
        foreach (var t in _db.Technicians.Where(x => x.Verification_Status == "Pending").OrderByDescending(x => x.Created_At).Take(6).ToList())
        {
            output.Add(new NotificationItem { Icon = "bi-person-vcard", Text = $"{t.Name} submitted documents for review", At = t.Created_At, Url = Route("admin.technicians.show", new { technician = t.Technician_ID }) });
        }
        foreach (var d in _db.DisputeTickets.Include(x => x.Booking).Where(x => x.Ticket_Status == "Open" || x.Ticket_Status == "Under Review").OrderByDescending(x => x.Created_At).Take(6).ToList())
        {
            output.Add(new NotificationItem { Icon = "bi-flag", Text = $"Dispute {d.Ref} · {d.Problem_Type} · {d.Booking?.Ref}", At = d.Created_At, Url = Route("admin.disputes.show", new { ticket = d.Ticket_ID }) });
        }
        foreach (var i in _db.Invoices.Include(x => x.Booking).Where(x => x.Paid_At != null).OrderByDescending(x => x.Paid_At).Take(4).ToList())
        {
            output.Add(new NotificationItem { Icon = "bi-cash-coin", Text = $"{i.Ref} paid · SAR " + Php.NumberFormat(i.Total_Amount, 2), At = i.Paid_At, Url = Route("admin.invoices") });
        }

        return output;
    }
}
