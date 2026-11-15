using Fixora.Data;
using Fixora.Models;
using BookingLine = Fixora.Models.BookingService;

namespace Fixora.Support.Services;

public class BookingService
{
    private readonly AppDbContext _db;
    private readonly SmsService _sms;

    public BookingService(AppDbContext db, SmsService sms)
    {
        _db = db;
        _sms = sms;
    }

    public Booking Create(HomeOwner o, BookingDraft draft)
    {
        var service = draft.Service()!;
        var tech = draft.Technician()!;
        var (line, district, _, _, _) = draft.Address(o);
        var nowFull = Clock.Now();
        var now = new DateTime(nowFull.Year, nowFull.Month, nowFull.Day, nowFull.Hour, nowFull.Minute, 0);
        var when = draft.IsExpress() ? now : draft.When()!.Value;

        Booking b;
        using (var tx = _db.Database.BeginTransaction())
        {
            b = new Booking
            {
                Home_owner_ID = o.Home_owner_ID,
                Technician_ID = tech.Technician_ID,
                Booking_Type = draft.Get("booking_type")!,
                Scheduled_Date_Time = when,
                Status = "Pending",
                Created_At = now,
                Job_Progress_Status = "Requested",
                Service_Address = Booking.FullAddress(line, district, o.City),
                Service_District = district,
            };
            _db.Bookings.Add(b);
            _db.SaveChanges();

            _db.BookingServices.Add(new BookingLine
            {
                Booking_ID = b.Booking_ID,
                Service_ID = service.Service_ID,
                Quantity = draft.Quantity(),
                Agreed_Price = service.Price,
            });
            _db.SaveChanges();
            tx.Commit();
        }

        var paths = new List<string>();
        foreach (var p in draft.Photos())
        {
            var dir = "uploads/bookings/" + b.Booking_ID;
            Directory.CreateDirectory(AppPaths.PublicPath(dir));
            var dest = dir + "/" + Path.GetFileName(p.Path);
            File.Move(AppPaths.PublicPath(p.Path), AppPaths.PublicPath(dest));
            paths.Add(dest);
        }
        if (paths.Count > 0)
        {
            b.Issue_Attachment_Photo = string.Join("|", paths);
            _db.SaveChanges();
        }

        _db.Load(b, "technician", "items.service");
        _sms.Send(o.Phone_Number, $"Fixora: Your {service.Service_Name} request {b.Ref} was sent to {tech.Name}.");
        _sms.SendQuiet(tech.Phone_Number, $"Fixora: New {b.Booking_Type} request {b.Ref} · {service.Service_Name} · {district}. Open the app to accept or decline.");

        return b;
    }

    public void Accept(Booking b)
    {
        b.Status = "Accepted";
        b.Job_Progress_Status = "Accepted";
        b.Accepted_At = Clock.Now();
        _db.SaveChanges();
        _sms.SendQuiet(b.Homeowner!.Phone_Number, $"Fixora: {b.Technician!.Name} accepted {b.Ref}.");
    }

    public void Decline(Booking b, string reason)
    {
        b.Status = "Rejected";
        b.Decline_Reason = reason;
        _db.SaveChanges();
        _sms.SendQuiet(b.Homeowner!.Phone_Number, $"Fixora: {b.Technician!.First_Name} couldn't take {b.Ref}. Send it to another technician in the app.");
    }

    public void Resend(Booking b, Technician t)
    {
        b.Technician_ID = t.Technician_ID;
        b.Status = "Pending";
        b.Job_Progress_Status = "Requested";
        b.Decline_Reason = null;
        _db.SaveChanges();
        _db.Entry(b).Reference(x => x.Technician).Load();
        _sms.Send(b.Homeowner!.Phone_Number, $"Fixora: Your request {b.Ref} was sent to {t.Name}.");
        _sms.SendQuiet(t.Phone_Number, $"Fixora: New {b.Booking_Type} request {b.Ref} · {b.Service_District}. Open the app to accept or decline.");
    }

    public void Cancel(Booking b, string? reason, string by = "homeowner")
    {
        b.Status = "Cancelled";
        b.Cancelled_At = Clock.Now();
        b.Cancel_Reason = !string.IsNullOrEmpty(reason) ? reason : (by == "admin" ? "Cancelled by Fixora admin." : null);
        _db.SaveChanges();
        _sms.SendQuiet(b.Technician!.Phone_Number, $"Fixora: {b.Ref} was cancelled.");
        if (by == "admin")
        {
            _sms.SendQuiet(b.Homeowner!.Phone_Number, $"Fixora: {b.Ref} was cancelled by Fixora support.");
        }
    }

    public string? NextStep(Booking b)
    {
        if (b.Status != "Accepted")
        {
            return null;
        }

        if (b.Job_Progress_Status == "Accepted")
        {
            return "on_the_way";
        }
        if (b.Job_Progress_Status == "On the way" && !b.Arrived_At.HasValue)
        {
            return "arrived";
        }
        if (b.Job_Progress_Status == "On the way")
        {
            return "start";
        }
        if (b.Job_Progress_Status == "In progress")
        {
            return "complete";
        }

        return null;
    }

    public bool Progress(Booking b, string step)
    {
        if (NextStep(b) != step)
        {
            return false;
        }
        var o = b.Homeowner!;
        switch (step)
        {
            case "on_the_way":
                b.Job_Progress_Status = "On the way";
                b.On_The_Way_At = Clock.Now();
                _sms.SendQuiet(o.Phone_Number, $"Fixora: {b.Technician!.First_Name} is on the way · {b.Ref}.");
                break;
            case "arrived":
                b.Arrived_At = Clock.Now();
                break;
            case "start":
                b.Job_Progress_Status = "In progress";
                b.Started_At = Clock.Now();
                break;
            case "complete":
                b.Status = "Completed";
                b.Job_Progress_Status = "Completed";
                b.Completed_At = Clock.Now();
                _sms.SendQuiet(o.Phone_Number, $"Fixora: {b.ServiceName()} {b.Ref} is complete. The invoice will follow.");
                break;
        }
        _db.SaveChanges();

        return true;
    }

    public bool SetRoomPrice(Booking b, double price)
    {
        var line = b.Items.FirstOrDefault();
        if (line == null || line.Service!.Unit != "room" || b.Status != "Pending")
        {
            return false;
        }
        var baseline = line.Service.Price;
        if (price < baseline * 0.75 || price > baseline * 1.25)
        {
            return false;
        }
        line.Agreed_Price = Php.Round(price, 2);
        _db.SaveChanges();

        return true;
    }

    public static Dictionary<string, string[]> StepsLabel()
    {
        return new Dictionary<string, string[]>
        {
            ["on_the_way"] = new[] { "On my way", "bi-truck" },
            ["arrived"] = new[] { "I have arrived", "bi-geo-alt" },
            ["start"] = new[] { "Start the job", "bi-tools" },
            ["complete"] = new[] { "Mark as completed", "bi-check2-circle" },
        };
    }
}
