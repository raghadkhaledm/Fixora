using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Middleware;

public class EncryptCookies
{
    public static readonly string[] Except = Array.Empty<string>();

    private readonly RequestDelegate _next;

    public EncryptCookies(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        return _next(context);
    }
}
