using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Authentication;

public class GuardAuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public GuardAuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        foreach (var guard in Auth.Guards)
        {
            var result = await context.AuthenticateAsync(guard);
            if (result.Succeeded && result.Principal != null)
            {
                context.Items["fx.principal." + guard] = result.Principal;
            }
        }

        await _next(context);
    }
}
