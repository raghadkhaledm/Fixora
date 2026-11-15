using Fixora.Data;
using Fixora.Models;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class SlotService
{
    private readonly AppDbContext _db;
    private Dictionary<int, List<DateTime>>? _busy;
    private List<int> _techIds = new();

    public SlotService(AppDbContext db)
    {
        _db = db;
    }

    public DateTime First()
    {
        return Clock.Now().AddDays(1).Date;
    }

    public DateTime Last()
    {
        return Clock.Now().AddDays(FixoraConfig.Current.DaysAhead).Date;
    }

    public string Label(string start)
    {
        var s = DateTime.ParseExact(start, "HH:mm", System.Globalization.CultureInfo.InvariantCulture);

        return s.Format("H:i") + " – " + s.AddHours(2).Format("H:i");
    }

    private void Prepare(Models.Service service, string district, string city)
    {
        if (_busy != null)
        {
            return;
        }
        _techIds = _db.Technicians
            .Where(t => t.Verification_Status == "Verified" && t.City == city)
            .Where(t => t.Services.Any(s => s.Service_ID == service.Service_ID))
            .ToList()
            .Where(t => t.Zones.Contains(district))
            .Select(t => t.Technician_ID)
            .ToList();

        _busy = new Dictionary<int, List<DateTime>>();
        if (_techIds.Count > 0)
        {
            var since = First().AddHours(-2);
            var rows = _db.Bookings
                .Where(b => _techIds.Contains(b.Technician_ID) && (b.Status == "Pending" || b.Status == "Accepted"))
                .Where(b => b.Scheduled_Date_Time >= since)
                .Select(b => new { b.Technician_ID, b.Scheduled_Date_Time })
                .ToList();
            foreach (var b in rows)
            {
                if (!_busy.ContainsKey(b.Technician_ID))
                {
                    _busy[b.Technician_ID] = new List<DateTime>();
                }
                _busy[b.Technician_ID].Add(b.Scheduled_Date_Time);
            }
        }
    }

    private bool SlotFree(DateTime start)
    {
        foreach (var id in _techIds)
        {
            var clash = false;
            if (_busy!.TryGetValue(id, out var list))
            {
                foreach (var at in list)
                {
                    if (at > start.AddHours(-2) && at < start.AddHours(2))
                    {
                        clash = true;
                        break;
                    }
                }
            }
            if (!clash)
            {
                return true;
            }
        }

        return false;
    }

    public List<SlotInfo> ForDay(DateTime day, Models.Service service, string district, string city)
    {
        Prepare(service, district, city);
        var output = new List<SlotInfo>();
        foreach (var s in FixoraConfig.Current.Slots)
        {
            var start = DateTime.Parse(day.Format("Y-m-d") + " " + s);
            output.Add(new SlotInfo { Start = s, Label = Label(s), Free = InRange(day) && SlotFree(start) });
        }

        return output;
    }

    public int FreeCount(DateTime day, Models.Service service, string district, string city)
    {
        return ForDay(day, service, district, city).Count(s => s.Free);
    }

    public List<string> FullDays(Models.Service service, string district, string city)
    {
        var full = new List<string>();
        for (var d = First(); d <= Last(); d = d.AddDays(1))
        {
            if (FreeCount(d, service, district, city) == 0)
            {
                full.Add(d.Format("Y-m-d"));
            }
        }

        return full;
    }

    public bool InRange(DateTime day)
    {
        var d = day.Date;

        return d >= First() && d <= Last();
    }
}
