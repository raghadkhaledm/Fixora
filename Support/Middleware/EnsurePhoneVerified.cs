using Fixora.Models;
using Fixora.Support.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Fixora.Support.Middleware;

public class EnsurePhoneVerified : ActionFilterAttribute
{
    private readonly string _guard;

    public EnsurePhoneVerified(string guard = "homeowner")
    {
        _guard = guard;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var u = Auth.Guard(_guard).User();
        var verified = u switch
        {
            HomeOwner h => h.Phone_Verified_At.HasValue,
            Technician t => t.Phone_Verified_At.HasValue,
            _ => true,
        };
        if (u != null && !verified)
        {
            context.Result = new RedirectToRouteResult("verify.show", null);
        }
    }
}
