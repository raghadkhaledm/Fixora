using System.Collections;
using System.Collections.Concurrent;
using Fixora.Support.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace Fixora.Support;

public class UrlHelperFactoryAccessor
{
    private static readonly ConcurrentDictionary<string, string[]> Parameters = new();

    private readonly IUrlHelper _url;

    public UrlHelperFactoryAccessor()
    {
        var context = Current.Context;
        var actionContext = new ActionContext(context, context.GetRouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        _url = context.RequestServices.GetRequiredService<IUrlHelperFactory>().GetUrlHelper(actionContext);
    }

    private static string[] ParametersOf(string name)
    {
        return Parameters.GetOrAdd(name, key =>
        {
            var sources = Current.Context.RequestServices.GetServices<EndpointDataSource>();
            foreach (var source in sources)
            {
                foreach (var endpoint in source.Endpoints.OfType<RouteEndpoint>())
                {
                    if (endpoint.Metadata.GetMetadata<IRouteNameMetadata>()?.RouteName == key)
                    {
                        return endpoint.RoutePattern.Parameters.Select(p => p.Name).ToArray();
                    }
                }
            }

            return Array.Empty<string>();
        });
    }

    private static object? Normalize(string name, object? values)
    {
        switch (values)
        {
            case null:
                return null;
            case RouteValueDictionary:
                return values;
            case IDictionary dict:
                var rvd = new RouteValueDictionary();
                foreach (DictionaryEntry de in dict)
                {
                    rvd[de.Key.ToString() ?? ""] = de.Value;
                }

                return rvd;
            case string or int or long or short or Guid:
                var first = ParametersOf(name).FirstOrDefault();

                return first != null ? new RouteValueDictionary { [first] = values } : null;
            case IList list:
                var names = ParametersOf(name);
                var positional = new RouteValueDictionary();
                for (var i = 0; i < list.Count && i < names.Length; i++)
                {
                    positional[names[i]] = list[i];
                }

                return positional;
            default:
                return values;
        }
    }

    public string Route(string name, object? values = null)
    {
        return _url.RouteUrl(name, Normalize(name, values)) ?? "/";
    }

    public static string RouteUrl(string name, object? values = null)
    {
        return new UrlHelperFactoryAccessor().Route(name, values);
    }
}
