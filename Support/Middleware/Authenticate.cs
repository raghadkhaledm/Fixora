using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Fixora.Support.Middleware;

public static class Authenticate
{
    public static string RedirectTo(HttpRequest request)
    {
        var path = request.Path.Value?.Trim('/') ?? "";
        var isAdmin = path == "admin" || path.StartsWith("admin/");

        return isAdmin ? "/admin/login" : "/login";
    }

    public static Task OnRedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        var accepts = context.Request.Headers["Accept"].ToString();
        if (accepts.Contains("json") || context.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        }
        context.Response.Redirect(RedirectTo(context.Request));

        return Task.CompletedTask;
    }
}
