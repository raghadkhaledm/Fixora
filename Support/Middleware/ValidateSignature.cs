using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Middleware;

public class ValidateSignature
{
    public static readonly string[] Except = Array.Empty<string>();

    private readonly RequestDelegate _next;
    private readonly string _key;

    public ValidateSignature(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _key = configuration["App:Key"] ?? "";
    }

    public static string Sign(string url, string key)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));

        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(url))).ToLowerInvariant();
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var signature = context.Request.Query["signature"].ToString();
        if (signature != "")
        {
            var query = context.Request.Query
                .Where(q => q.Key != "signature" && !Except.Contains(q.Key))
                .OrderBy(q => q.Key)
                .Select(q => q.Key + "=" + q.Value);
            var url = context.Request.Scheme + "://" + context.Request.Host + context.Request.Path + "?" + string.Join("&", query);
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Sign(url, _key)), Encoding.UTF8.GetBytes(signature)))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;

                return;
            }
        }

        await _next(context);
    }
}
