using Fixora.Data;

namespace Fixora.Support.Rules;

public static class AccountUniqueness
{
    public static bool EmailTaken(AppDbContext db, string? email, string? ignoreTable = null, int? ignoreId = null)
    {
        var e = (email ?? "").ToLowerInvariant();

        return db.HomeOwners.Any(h => h.Email == e && !(ignoreTable == "Home_Owner" && h.Home_owner_ID == ignoreId))
            || db.Technicians.Any(t => t.Email == e && !(ignoreTable == "Technician" && t.Technician_ID == ignoreId))
            || db.Admins.Any(a => a.Email == e && !(ignoreTable == "Admin" && a.Admin_ID == ignoreId));
    }

    public static bool PhoneTaken(AppDbContext db, string? phone, string? ignoreTable = null, int? ignoreId = null)
    {
        return db.HomeOwners.Any(h => h.Phone_Number == phone && !(ignoreTable == "Home_Owner" && h.Home_owner_ID == ignoreId))
            || db.Technicians.Any(t => t.Phone_Number == phone && !(ignoreTable == "Technician" && t.Technician_ID == ignoreId));
    }

    public static bool NationalIdTaken(AppDbContext db, string? nationalId, int? ignoreId = null)
    {
        return db.Technicians.Any(t => t.National_ID == nationalId && t.Technician_ID != ignoreId);
    }
}
