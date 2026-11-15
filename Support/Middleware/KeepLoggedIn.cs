using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Middleware;

public class KeepLoggedIn
{
    public const string COOKIE = "fx_keep";

    public static readonly TimeSpan ExtendedLifetime = TimeSpan.FromMinutes(60 * 24 * 30);

    private readonly RequestDelegate _next;

    public KeepLoggedIn(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Cookies[COOKIE] == "1")
        {
            context.Items["fx.session.lifetime"] = ExtendedLifetime;
        }

        await _next(context);
    }
}
