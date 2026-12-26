using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace CookApp.Api;

internal sealed partial class RequestLogging(RequestDelegate next, ILogger<RequestLogging> logger)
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
        var level = status >= 500 ? LogLevel.Error : LogLevel.Information;
        if (logger.IsEnabled(level))
        {
            var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var errorType = context.Features.Get<IExceptionHandlerFeature>()?.Error.GetType().Name;
            LogRequest(level, context.Request.Method, route, status, elapsedMs, context.TraceIdentifier, errorType);
        }
    }

    [LoggerMessage(EventId = 0, SkipEnabledCheck = true,
        Message = "HTTP {Method} {Route} returned {StatusCode} in {ElapsedMs} ms. RequestId={RequestId} Error={ErrorType}")]
    private partial void LogRequest(LogLevel level, string method, string? route, int statusCode,
        double elapsedMs, string requestId, string? errorType);
}
