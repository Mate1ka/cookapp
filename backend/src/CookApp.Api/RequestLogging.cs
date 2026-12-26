using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace CookApp.Api;

internal sealed class RequestLogging(RequestDelegate next, ILogger<RequestLogging> logger)
{
    public const string RequestIdHeader = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[RequestIdHeader] = context.TraceIdentifier;
            return Task.CompletedTask;
        });

        await next(context);

        var status = context.Response.StatusCode;
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        logger.Log(status >= 500 ? LogLevel.Error : LogLevel.Information,
            "HTTP {Method} {Route} returned {StatusCode} in {ElapsedMs} ms. RequestId={RequestId} Error={ErrorType}",
            context.Request.Method, route, status, Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            context.TraceIdentifier, error?.GetType().Name);
    }
}
