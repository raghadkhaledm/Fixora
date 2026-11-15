using Fixora.Models;
using Fixora.Support.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Fixora.Support.Middleware;

public class EnsureTechnicianVerified : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var t = Auth.Guard("technician").User<Technician>();
        if (t != null && !t.Phone_Verified_At.HasValue)
        {
            context.Result = new RedirectToRouteResult("verify.show", null);

            return;
        }
        if (t != null && t.Verification_Status != "Verified")
        {
            context.Result = new RedirectToRouteResult("tech.pending", null);
        }
    }
}
