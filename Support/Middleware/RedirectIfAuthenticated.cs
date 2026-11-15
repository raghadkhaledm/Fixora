using Fixora.Models;
using Fixora.Support.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Fixora.Support.Middleware;

public class RedirectIfAuthenticated : ActionFilterAttribute
{
    private readonly string[] _guards;

    public RedirectIfAuthenticated(params string[] guards)
    {
        _guards = guards;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var guards = _guards.Length > 0 ? _guards : new[] { "homeowner", "technician", "admin" };
        foreach (var g in guards)
        {
            if (Auth.Guard(g).Check())
            {
                var u = Auth.Guard(g).User();
                var route = g switch
                {
                    "admin" => "admin.dashboard",
                    "technician" => !((Technician)u!).Phone_Verified_At.HasValue
                        ? "verify.show"
                        : (((Technician)u).Verification_Status == "Verified" ? "tech.jobs" : "tech.pending"),
                    _ => ((HomeOwner)u!).Phone_Verified_At.HasValue ? "home" : "verify.show",
                };
                context.Result = new RedirectToRouteResult(route, null);

                return;
            }
        }
    }
}
