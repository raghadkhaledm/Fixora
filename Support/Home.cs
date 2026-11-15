using Fixora.Models;
using Fixora.Models.Concerns;
using Fixora.Support.Authentication;
using Fixora.Support.Http;
using Microsoft.AspNetCore.Mvc;

namespace Fixora.Support;

public static class Home
{
    public static string? Current()
    {
        var url = new UrlHelperFactoryAccessor();
        if (Auth.Guard("admin").Check())
        {
            return url.Route("admin.dashboard");
        }
        if (Auth.Guard("technician").Check())
        {
            return url.Route("tech.jobs");
        }
        var o = Auth.Guard("homeowner").User<HomeOwner>();
        if (o != null)
        {
            return o.Phone_Verified_At.HasValue ? url.Route("home") : url.Route("verify.show");
        }

        return null;
    }

    public static (FixoraAccount?, string?) User()
    {
        foreach (var g in new[] { "admin", "technician", "homeowner" })
        {
            var u = Auth.Guard(g).User();
            if (u != null)
            {
                return (u, g);
            }
        }

        return (null, null);
    }
}
