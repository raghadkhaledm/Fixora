using Fixora.Data;
using Fixora.Models;
using Fixora.Models.Concerns;

namespace Fixora.Support.Services;

public class AccountLookup
{
    private readonly AppDbContext _db;

    public AccountLookup(AppDbContext db)
    {
        _db = db;
    }

    public (FixoraAccount?, string?) Find(string identifier, bool admin = false)
    {
        var id = identifier.Trim();
        var byEmail = id.Contains('@');
        var val = byEmail ? id.ToLowerInvariant() : Phone.Normalize(id);

        var guards = admin ? new[] { "admin" } : new[] { "homeowner", "technician" };
        foreach (var guard in guards)
        {
            FixoraAccount? u = guard switch
            {
                "admin" => byEmail
                    ? _db.Admins.FirstOrDefault(a => a.Email == val)
                    : _db.Admins.FirstOrDefault(a => a.Phone_Number == val),
                "homeowner" => byEmail
                    ? _db.HomeOwners.FirstOrDefault(h => h.Email == val)
                    : _db.HomeOwners.FirstOrDefault(h => h.Phone_Number == val),
                _ => byEmail
                    ? _db.Technicians.FirstOrDefault(t => t.Email == val)
                    : _db.Technicians.FirstOrDefault(t => t.Phone_Number == val),
            };
            if (u != null && !(u.Email ?? "").EndsWith("@fixora.invalid"))
            {
                return (u, guard);
            }
        }

        return (null, null);
    }

    public string ThrottleKey(string identifier, string ip, string scope = "login")
    {
        var id = identifier.Contains('@') ? identifier.Trim().ToLowerInvariant() : Phone.Normalize(identifier);

        return scope + "|" + id + "|" + ip;
    }
}
