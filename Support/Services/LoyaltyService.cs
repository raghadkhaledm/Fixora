using Fixora.Data;
using Fixora.Models;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class LoyaltyService
{
    private readonly AppDbContext _db;

    public LoyaltyService(AppDbContext db)
    {
        _db = db;
    }

    public string? SetDiscount(Invoice inv, int points)
    {
        var o = inv.Booking!.Homeowner!;
        if (points == 0)
        {
            inv.Points_Discount = 0;
            inv.Total_Amount = inv.GrossTotal();
            _db.SaveChanges();

            return null;
        }
        var tiers = FixoraConfig.Current.Tiers;
        if (!tiers.ContainsKey(points) || o.Loyalty_Points < points)
        {
            return "You don't have enough points for this reward.";
        }
        double sar = tiers[points];
        if (inv.GrossTotal() - sar <= 0)
        {
            return "This reward is larger than the invoice total.";
        }
        inv.Points_Discount = sar;
        inv.Total_Amount = Php.Round(inv.GrossTotal() - sar, 2);
        _db.SaveChanges();

        return null;
    }

    public int PointsFor(Invoice inv)
    {
        var match = FixoraConfig.Current.Tiers.Where(t => t.Value == (int)inv.Points_Discount).Select(t => t.Key).FirstOrDefault();

        return match;
    }

    public int OnPaid(Invoice inv)
    {
        var b = inv.Booking!;
        var ownerId = b.Home_owner_ID;
        var o = _db.HomeOwners.FromSqlInterpolated($"SELECT * FROM Home_Owner WITH (UPDLOCK, ROWLOCK) WHERE Home_owner_ID = {ownerId}").AsTracking().FirstOrDefault() ?? b.Homeowner!;
        if (inv.Points_Discount > 0)
        {
            var pts = PointsFor(inv);
            if (pts > 0)
            {
                _db.LoyaltyTransactions.Add(new LoyaltyTransaction
                {
                    Home_owner_ID = o.Home_owner_ID,
                    Points_Earned = 0,
                    Points_Redeemed = pts,
                    Transaction_Type = "Redeemed",
                    Transaction_Date = Clock.Now(),
                    Booking_ID = b.Booking_ID,
                });
                o.Loyalty_Points = Math.Max(0, o.Loyalty_Points - pts);
                _db.SaveChanges();
            }

            return 0;
        }
        var earn = inv.PointsToEarn();
        if (earn > 0)
        {
            _db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                Home_owner_ID = o.Home_owner_ID,
                Points_Earned = earn,
                Points_Redeemed = 0,
                Transaction_Type = "Earned",
                Transaction_Date = Clock.Now(),
                Booking_ID = b.Booking_ID,
            });
            o.Loyalty_Points += earn;
            _db.SaveChanges();
        }

        return earn;
    }

    public int Reverse(Invoice inv, double refund)
    {
        var b = inv.Booking!;
        var earned = _db.LoyaltyTransactions.Where(l => l.Booking_ID == b.Booking_ID && l.Transaction_Type == "Earned").Sum(l => (int?)l.Points_Earned) ?? 0;
        var already = _db.LoyaltyTransactions.Where(l => l.Booking_ID == b.Booking_ID && l.Transaction_Type == "Reversed").Sum(l => (int?)l.Points_Redeemed) ?? 0;
        var o = b.Homeowner!;
        var rev = (int)Math.Min(Math.Min(Php.Floor(refund), Math.Max(0, earned - already)), o.Loyalty_Points);
        if (rev > 0)
        {
            _db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                Home_owner_ID = o.Home_owner_ID,
                Points_Earned = 0,
                Points_Redeemed = rev,
                Transaction_Type = "Reversed",
                Transaction_Date = Clock.Now(),
                Booking_ID = b.Booking_ID,
            });
            o.Loyalty_Points = Math.Max(0, o.Loyalty_Points - rev);
            _db.SaveChanges();
        }

        return rev;
    }
}
