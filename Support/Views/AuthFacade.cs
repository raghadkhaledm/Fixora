using Fixora.Models.Concerns;
using Fixora.Support.Authentication;

namespace Fixora.Support.Views;

public class AuthFacade
{
    private readonly string? _guard;

    public AuthFacade(string? guard = null)
    {
        _guard = guard;
    }

    public AuthGuard Guard(string name) => Auth.Guard(name);

    public FixoraAccount? User()
    {
        if (_guard != null)
        {
            return Auth.Guard(_guard).User();
        }
        foreach (var g in Auth.Guards)
        {
            var u = Auth.Guard(g).User();
            if (u != null)
            {
                return u;
            }
        }

        return null;
    }

    public bool Check() => User() != null;

    public bool Guest() => User() == null;

    public int? Id() => User()?.GetKey();
}
