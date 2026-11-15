using Fixora.Data;
using Fixora.Models;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class TechnicianSearch
{
    public static readonly Dictionary<string, string[]> SORTS = new()
    {
        ["nearest"] = new[] { "Nearest first", "bi-check2" },
        ["rating"] = new[] { "Highest rated", "bi-star" },
        ["fastest"] = new[] { "Fastest arrival", "bi-lightning-charge" },
        ["reviews"] = new[] { "Most reviews", "bi-chat-square-text" },
        ["rate"] = new[] { "Lowest hourly rate", "bi-cash" },
    };

    private readonly AppDbContext _db;

    public TechnicianSearch(AppDbContext db)
    {
        _db = db;
    }

    public SearchResult Find(SearchCriteria c)
    {
        var service = c.Service;
        var candidates = _db.Technicians
            .Where(t => t.Verification_Status == "Verified")
            .Where(t => t.City == c.City)
            .Where(t => t.Services.Any(s => s.Service_ID == service.Service_ID))
            .Select(t => new
            {
                Tech = t,
                ReviewsCount = t.Reviews.Count(),
                JobsCount = t.Bookings.Count(b => b.Status == "Completed"),
            })
            .ToList()
            .Where(x => x.Tech.Zones.Contains(c.District))
            .Where(x => !c.Exclude.Contains(x.Tech.Technician_ID))
            .ToList();

        var zoneTotal = candidates.Count;
        var isExpress = c.Type == "Express";

        var rows = candidates.Select(x =>
        {
            var t = x.Tech;
            var km = Fx.Km(c.Lat, c.Lng, t.Latitude, t.Longitude);
            var free = isExpress ? t.Is_Available : IsFree(t.Technician_ID, c.When, c.Booking);

            return new TechnicianRow
            {
                Tech = t,
                Km = Php.Round(km, 1),
                Eta = Fx.Eta(km),
                Rating = t.Average_Rating,
                Reviews = x.ReviewsCount,
                Jobs = x.JobsCount,
                Free = free,
            };
        }).ToList();

        var busy = rows.Count(r => !r.Free);
        if (!isExpress || c.Available)
        {
            rows = rows.Where(r => r.Free).ToList();
        }
        if (c.Rating.HasValue && c.Rating.Value != 0)
        {
            rows = rows.Where(r => (r.Rating ?? 0) >= c.Rating.Value).ToList();
        }
        if (c.Km.HasValue && c.Km.Value != 0)
        {
            rows = rows.Where(r => r.Km <= c.Km.Value).ToList();
        }

        rows = Sort(rows, c.Sort);

        int? best = null;
        var free2 = rows.Where(r => r.Free).ToList();
        if (free2.Count > 0)
        {
            var top = free2.Max(r => r.Rating ?? 0);
            var pool = top > 0 ? free2.Where(r => (r.Rating ?? 0) >= top - 0.3).ToList() : free2;
            best = pool.OrderBy(r => r.Km).First().Tech.Technician_ID;
        }

        return new SearchResult { Rows = rows, Busy = busy, ZoneTotal = zoneTotal, Best = best };
    }

    public List<TechnicianRow> Sort(List<TechnicianRow> rows, string sort)
    {
        return sort switch
        {
            "rating" => rows.OrderByDescending(r => r.Rating ?? 0).ThenBy(r => r.Km).ToList(),
            "fastest" => rows.OrderBy(r => r.Eta).ThenBy(r => r.Km).ToList(),
            "reviews" => rows.OrderByDescending(r => r.Reviews).ThenBy(r => r.Km).ToList(),
            "rate" => rows.OrderBy(r => r.Tech.Hourly_Rate).ThenBy(r => r.Km).ToList(),
            _ => rows.OrderBy(r => r.Km).ThenByDescending(r => r.Rating ?? 0).ToList(),
        };
    }

    public bool IsFree(int techId, DateTime? start, int? ignoreBooking = null)
    {
        if (start == null)
        {
            return true;
        }
        var end = start.Value.AddHours(2);
        var from = start.Value.AddHours(-2);

        var query = _db.Bookings
            .Where(b => b.Technician_ID == techId && (b.Status == "Pending" || b.Status == "Accepted"));
        if (ignoreBooking.HasValue)
        {
            query = query.Where(b => b.Booking_ID != ignoreBooking.Value);
        }

        return !query
            .Where(b => b.Scheduled_Date_Time < end)
            .Where(b => b.Scheduled_Date_Time > from)
            .Any();
    }

    public bool StillMatches(Technician t, SearchCriteria c)
    {
        var copy = new SearchCriteria
        {
            Service = c.Service,
            District = c.District,
            City = c.City,
            Lat = c.Lat,
            Lng = c.Lng,
            Type = c.Type,
            When = c.When,
            Booking = c.Booking,
            Exclude = new List<int>(),
            Rating = 0,
            Km = 0,
            Available = true,
            Sort = c.Sort,
        };
        var res = Find(copy);

        return res.Rows.Any(r => r.Tech.Technician_ID == t.Technician_ID);
    }
}
