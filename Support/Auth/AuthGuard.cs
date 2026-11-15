using System.Security.Claims;
using Fixora.Models;
using Fixora.Models.Concerns;
using Fixora.Support.Http;
using Microsoft.AspNetCore.Authentication;

namespace Fixora.Support.Authentication;

public class AuthGuard
{
    public string Name { get; }

    public AuthGuard(string name)
    {
        Name = name;
    }

    private string ItemKey => "fx.guard." + Name;

    public bool Check()
    {
        return Id() != null;
    }

    public bool Guest()
    {
        return !Check();
    }

    public int? Id()
    {
        var principal = Current.Context.Items["fx.principal." + Name] as ClaimsPrincipal;
        var raw = principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return int.TryParse(raw, out var id) ? id : null;
    }

    public FixoraAccount? User()
    {
        if (Current.Context.Items.TryGetValue(ItemKey, out var cached))
        {
            return cached as FixoraAccount;
        }
        var id = Id();
        FixoraAccount? user = null;
        if (id != null)
        {
            var db = Current.Db();
            user = Name switch
            {
                "homeowner" => db.HomeOwners.Find(id.Value),
                "technician" => db.Technicians.Find(id.Value),
                "admin" => db.Admins.Find(id.Value),
                _ => null,
            };
        }
        Current.Context.Items[ItemKey] = user;

        return user;
    }

    public T? User<T>() where T : FixoraAccount
    {
        return User() as T;
    }

    public void Login(FixoraAccount user, bool persistent = false)
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.GetKey().ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, Name),
        }, Name);
        var principal = new ClaimsPrincipal(identity);
        var props = new AuthenticationProperties
        {
            IsPersistent = persistent,
            ExpiresUtc = persistent ? DateTimeOffset.UtcNow.AddDays(30) : null,
        };
        Current.Context.SignInAsync(Name, principal, props).GetAwaiter().GetResult();
        Current.Context.Items["fx.principal." + Name] = principal;
        Current.Context.Items[ItemKey] = user;
    }

    public void Logout()
    {
        Current.Context.SignOutAsync(Name).GetAwaiter().GetResult();
        Current.Context.Items.Remove("fx.principal." + Name);
        Current.Context.Items[ItemKey] = null;
    }

    public bool Validate(string? plain, string? hash)
    {
        return plain != null && hash != null && BCrypt.Net.BCrypt.Verify(plain, hash);
    }
}
