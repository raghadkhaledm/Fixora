using Fixora.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace Fixora.Support.Http;

public static class Current
{
    private static IHttpContextAccessor? _accessor;

    public static void Configure(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public static HttpContext Context => _accessor?.HttpContext ?? throw new InvalidOperationException("No active HTTP request.");

    public static bool HasContext => _accessor?.HttpContext != null;

    public static HttpRequest Request => Context.Request;

    public static ISession Session => Context.Session;

    public static string SessionId()
    {
        Session.SetString("_init", "1");

        return Session.Id;
    }

    public static AppDbContext Db()
    {
        return Context.RequestServices.GetRequiredService<AppDbContext>();
    }

    public static T Service<T>() where T : notnull
    {
        return Context.RequestServices.GetRequiredService<T>();
    }

    public static ITempDataDictionary TempData()
    {
        var factory = Context.RequestServices.GetRequiredService<ITempDataDictionaryFactory>();

        return factory.GetTempData(Context);
    }

    public static string Ip()
    {
        return Context.Connection.RemoteIpAddress?.ToString() ?? "";
    }

    public static string? RouteName()
    {
        return Context.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Routing.IRouteNameMetadata>()?.RouteName;
    }

    public static bool RouteIs(params string[] patterns)
    {
        var name = RouteName();
        if (name == null)
        {
            return false;
        }

        return patterns.Any(p => p.EndsWith("*") ? name.StartsWith(p.TrimEnd('*')) : name == p);
    }

    public static bool Is(params string[] patterns)
    {
        var path = Request.Path.Value?.Trim('/') ?? "";

        return patterns.Any(p =>
        {
            var pattern = p.Trim('/');
            return pattern.EndsWith("*") ? path.StartsWith(pattern.TrimEnd('*')) : path == pattern;
        });
    }

    public static bool ExpectsJson()
    {
        return Request.Headers["Accept"].ToString().Contains("json") || Request.Headers["X-Requested-With"] == "XMLHttpRequest";
    }
}
