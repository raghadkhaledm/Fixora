using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Middleware;

public class TrustHosts
{
    private readonly RequestDelegate _next;
    private readonly string[] _hosts;

    public TrustHosts(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        var appUrl = configuration["App:Url"];
        _hosts = appUrl != null && Uri.TryCreate(appUrl, UriKind.Absolute, out var uri) ? new[] { uri.Host } : Array.Empty<string>();
    }

    public string[] Hosts()
    {
        return _hosts;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (_hosts.Length > 0 && !_hosts.Any(h => context.Request.Host.Host == h || context.Request.Host.Host.EndsWith("." + h)))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;

            return;
        }

        await _next(context);
    }
}
