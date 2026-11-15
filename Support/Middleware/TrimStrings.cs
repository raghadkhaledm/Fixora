using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Middleware;

public class TrimStrings
{
    public static readonly string[] Except = { "current_password", "password", "password_confirmation" };

    private readonly RequestDelegate _next;

    public TrimStrings(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.HasFormContentType && context.Request.Method != "GET")
        {
            var form = await context.Request.ReadFormAsync();
            var trimmed = new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>();
            foreach (var kv in form)
            {
                trimmed[kv.Key] = Except.Contains(kv.Key)
                    ? kv.Value
                    : new Microsoft.Extensions.Primitives.StringValues(kv.Value.Select(v => v?.Trim()).ToArray());
            }
            context.Request.Form = new FormCollection(trimmed, form.Files);
        }

        await _next(context);
    }
}
