using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Middleware;

public class PreventRequestsDuringMaintenance
{
    public static readonly string[] Except = Array.Empty<string>();

    private readonly RequestDelegate _next;

    public PreventRequestsDuringMaintenance(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var flag = AppPaths.StoragePath("framework/down");
        if (File.Exists(flag) && !Except.Any(e => context.Request.Path.StartsWithSegments(e)))
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsync("Service Unavailable");

            return;
        }

        await _next(context);
    }
}
