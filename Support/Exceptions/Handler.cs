using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Fixora.Support.Exceptions;

public class Handler : IExceptionHandler
{
    public static readonly string[] DontFlash = { "current_password", "password", "password_confirmation" };

    private readonly ILogger<Handler> _log;

    public Handler(ILogger<Handler> log)
    {
        _log = log;
    }

    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        _log.LogError(exception, "Unhandled exception");

        return ValueTask.FromResult(false);
    }
}
