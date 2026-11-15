using Fixora.Data;
using Fixora.Models;
using Fixora.Support.Services.Reports;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class ReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    private Dictionary<string, string> Months(DateTime from, DateTime to)
    {
        var output = new Dictionary<string, string>();
        for (var m = new DateTime(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1))
        {
            output[m.Format("Y-m")] = m.Format("M Y");
        }

        return output;
    }

    public RevenueReport Revenue(DateTime from, DateTime to)
    {
        var end = to.EndOfDay();
        var paid = _db.Invoices
            .Include(i => i.Booking).ThenInclude(b => b!.Items).ThenInclude(x => x.Service).ThenInclude(s => s!.Type)
            .Where(i => i.Paid_At != null && i.Paid_At >= from && i.Paid_At <= end)
            .ToList();

        var rows = new List<RevenueRow>();
        foreach (var (k, label) in Months(from, to))
        {
            var g = paid.Where(i => i.Paid_At!.Value.Format("Y-m") == k).ToList();
            rows.Add(new RevenueRow
            {
                Label = label,
                Jobs = g.Count,
                Fees = g.Sum(i => i.Service_Commission_Fee),
                Express = g.Sum(i => i.Express_Fee),
                Revenue = g.Sum(i => i.Service_Commission_Fee + i.Express_Fee),
                Gmv = g.Sum(i => i.Total_Amount),
                Discounts = g.Sum(i => i.Points_Discount),
            });
        }

        var refunds = _db.DisputeTickets
            .Where(d => d.Ticket_Status == "Resolved" && d.Resolved_At >= from && d.Resolved_At <= end)
            .Sum(d => (double?)d.Refund_Amount) ?? 0;

        var byType = paid
            .GroupBy(i => i.Booking!.Service()?.Type?.Type_Name ?? "Other")
            .Select(g => new RevenueTypeRow
            {
                Label = g.Key,
                Jobs = g.Count(),
                Revenue = g.Sum(i => i.Service_Commission_Fee + i.Express_Fee),
                Gmv = g.Sum(i => i.Total_Amount),
            })
            .OrderByDescending(r => r.Gmv)
            .ToList();

        var byMethod = paid
            .GroupBy(i => i.Payment_Method ?? "")
            .Select(g => new RevenueMethodRow { Label = g.Key, N = g.Count(), Amount = g.Sum(i => i.Total_Amount) })
            .OrderByDescending(r => r.Amount)
            .ToList();

        return new RevenueReport
        {
            Rows = rows,
            ByType = byType,
            ByMethod = byMethod,
            Totals = new RevenueTotals
            {
                Revenue = paid.Sum(i => i.Service_Commission_Fee + i.Express_Fee),
                Fees = paid.Sum(i => i.Service_Commission_Fee),
                Express = paid.Sum(i => i.Express_Fee),
                Gmv = paid.Sum(i => i.Total_Amount),
                Jobs = paid.Count,
                Refunds = refunds,
            },
        };
    }

    public OperationsReport Operations(DateTime from, DateTime to)
    {
        var end = to.EndOfDay();
        var b = _db.Bookings
            .Include(x => x.Items).ThenInclude(i => i.Service).ThenInclude(s => s!.Type)
            .Where(x => x.Created_At >= from && x.Created_At <= end)
            .ToList();

        var byStatus = new[] { "Pending", "Accepted", "Rejected", "Cancelled", "Completed" }
            .Select(s => new LabelCount { Label = s, N = b.Count(x => x.Status == s) })
            .ToList();

        var byType = b
            .GroupBy(x => x.Service()?.Type?.Type_Name ?? "Other")
            .Select(g => new OperationsTypeRow
            {
                Label = g.Key,
                N = g.Count(),
                Completed = g.Count(x => x.Status == "Completed"),
                Express = g.Count(x => x.Booking_Type == "Express"),
            })
            .OrderByDescending(r => r.N)
            .ToList();

        var decided = b.Count(x => new[] { "Accepted", "Completed", "Rejected", "Cancelled" }.Contains(x.Status));
        var accept = b.Where(x => x.Accepted_At.HasValue).Select(x => x.Created_At.DiffInMinutes(x.Accepted_At!.Value)).ToList();
        var arrive = b.Where(x => x.Arrived_At.HasValue && x.IsExpress()).Select(x => x.Created_At.DiffInMinutes(x.Arrived_At!.Value)).ToList();
        var disputes = _db.DisputeTickets.Where(d => d.Created_At >= from && d.Created_At <= end).ToList();
        var completed = b.Count(x => x.Status == "Completed");

        return new OperationsReport
        {
            ByStatus = byStatus,
            ByType = byType,
            Total = b.Count,
            Express = b.Count(x => x.Booking_Type == "Express"),
            Fulfilment = decided > 0 ? Php.Round((double)completed / decided * 100, 1) : 0,
            DeclineRate = b.Count > 0 ? Php.Round((double)b.Count(x => x.Decline_Reason != null) / b.Count * 100, 1) : 0,
            AvgAccept = accept.Count > 0 ? Php.Round(accept.Average(), 1) : null,
            AvgArrive = arrive.Count > 0 ? Php.Round(arrive.Average(), 1) : null,
            Disputes = new DisputeStats
            {
                Total = disputes.Count,
                Open = disputes.Count(d => d.Ticket_Status == "Open" || d.Ticket_Status == "Under Review"),
                Resolved = disputes.Count(d => d.Ticket_Status == "Resolved"),
                Rejected = disputes.Count(d => d.Ticket_Status == "Rejected"),
                Rate = completed > 0 ? Php.Round((double)disputes.Count / Math.Max(1, completed) * 100, 1) : 0,
            },
        };
    }

    public UsersReport Users(DateTime from, DateTime to)
    {
        var end = to.EndOfDay();
        var owners = _db.HomeOwners.Where(h => h.Created_At >= from && h.Created_At <= end && !h.Email.EndsWith("@fixora.invalid")).ToList();
        var techs = _db.Technicians.Where(t => t.Created_At >= from && t.Created_At <= end && !t.Email.EndsWith("@fixora.invalid")).ToList();
        var reviews = _db.Reviews.Where(r => r.Created_At >= from && r.Created_At <= end).ToList();

        var rows = new List<UsersRow>();
        foreach (var (k, label) in Months(from, to))
        {
            var rv = reviews.Where(r => r.Created_At.Format("Y-m") == k).ToList();
            rows.Add(new UsersRow
            {
                Label = label,
                Owners = owners.Count(o => o.Created_At.Format("Y-m") == k),
                Techs = techs.Count(t => t.Created_At.Format("Y-m") == k),
                Reviews = rv.Count,
                Rating = rv.Count > 0 ? Php.Round(rv.Average(r => r.Rating_Score), 2) : null,
            });
        }

        var all = _db.Technicians.Where(t => !t.Email.EndsWith("@fixora.invalid")).ToList();

        return new UsersReport
        {
            Rows = rows,
            NewOwners = owners.Count,
            NewTechs = techs.Count,
            ActiveOwners = _db.Bookings.Where(b => b.Created_At >= from && b.Created_At <= end).Select(b => b.Home_owner_ID).Distinct().Count(),
            UnverifiedPhones = _db.HomeOwners.Count(h => h.Phone_Verified_At == null),
            Onboarding = new[] { "Pending", "Verified", "Rejected" }
                .Select(s => new LabelCount { Label = s, N = all.Count(t => t.Verification_Status == s) })
                .ToList(),
            Available = all.Count(t => t.Verification_Status == "Verified" && t.Is_Available),
            Verified = all.Count(t => t.Verification_Status == "Verified"),
            ByCity = all
                .Where(t => t.Verification_Status == "Verified")
                .GroupBy(t => t.City)
                .Select(g => new LabelCount { Label = g.Key, N = g.Count() })
                .ToList(),
            AvgRating = Php.Round(_db.Reviews.Average(r => (double?)r.Rating_Score) ?? 0, 2),
        };
    }
}
