using CookApp.Api;
using CookApp.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Mvc.Infrastructure;

const string version = "v1";
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders().AddJsonConsole();
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

builder.Services.AddPostgres(builder.Configuration.GetConnectionString("CookApp"));
builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres", timeout: TimeSpan.FromSeconds(3));
builder.Services.AddControllers(options => options.Conventions.Add(new ApiRoutePrefix($"api/{version}")))
    .AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false);
builder.Services.AddOpenApi(version, options => options.AddDocumentTransformer((document, context, _) =>
{
    document.Info.Version = context.DocumentName;
    return Task.CompletedTask;
}));
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
        context.ProblemDetails.Extensions["requestId"] = context.HttpContext.TraceIdentifier);

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (origins.Any(origin => !Uri.TryCreate(origin, UriKind.Absolute, out var uri)
    || uri.Scheme is not ("http" or "https") || origin != uri.GetLeftPart(UriPartial.Authority)
    || uri.UserInfo.Length != 0))
{
    throw new InvalidOperationException("Cors:AllowedOrigins must contain HTTP(S) origins without paths.");
}
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(origins)
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Content-Type", "Authorization")
    .WithExposedHeaders(RequestLogging.RequestIdHeader)
    .AllowCredentials()));

var app = builder.Build();

app.UseRouting();
app.UseMiddleware<RequestLogging>();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // RequestLogging records the failure without exception messages or request data.
    SuppressDiagnosticsCallback = _ => true,
    StatusCodeSelector = error => error is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
    ExceptionHandler = WriteProblemAsync
});
app.UseStatusCodePages(context => WriteProblemAsync(context.HttpContext));
app.UseHttpsRedirection();
app.UseCors();

app.MapControllers();
app.MapOpenApi();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    ResponseWriter = (context, report) => context.Response.StatusCode == StatusCodes.Status200OK
        ? context.Response.WriteAsync(report.Status.ToString())
        : WriteProblemAsync(context)
});

app.Run();

static Task WriteProblemAsync(HttpContext context)
{
    var factory = context.RequestServices.GetRequiredService<ProblemDetailsFactory>();
    var problem = factory.CreateProblemDetails(context, context.Response.StatusCode);
    return Results.Json(problem, contentType: "application/problem+json").ExecuteAsync(context);
}

public partial class Program;


