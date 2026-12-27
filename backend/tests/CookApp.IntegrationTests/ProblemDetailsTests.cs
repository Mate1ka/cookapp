using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace CookApp.IntegrationTests;

public class ProblemDetailsTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("GET", "/", null, HttpStatusCode.NotFound)]
    [InlineData("GET", "/api/v1/unknown?token=private-query", null, HttpStatusCode.NotFound)]
    [InlineData("POST", "/api/v1", null, HttpStatusCode.MethodNotAllowed)]
    [InlineData("GET", "/api/v1/test/failure", null, HttpStatusCode.InternalServerError)]
    [InlineData("POST", "/api/v1/test", "{", HttpStatusCode.BadRequest)]
    [InlineData("POST", "/api/v1/test", """{"quantity":0}""", HttpStatusCode.BadRequest, "Quantity")]
    public async Task ErrorsIncludeRequestIdAndSafeDetails(
        string method, string path, string? json, HttpStatusCode status, string? invalidField = null)
    {
        await using var api = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddControllers().AddApplicationPart(typeof(TestController).Assembly)));
        using var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Authorization", "Bearer private-token");
        if (status == HttpStatusCode.NotFound)
        {
            request.Headers.Add("Accept", "text/html");
        }
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        var token = TestContext.Current.CancellationToken;
        using var response = await client.SendAsync(request, token);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("http://localhost:5173", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("X-Request-Id", response.Headers.GetValues("Access-Control-Expose-Headers"));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(token);
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("title").GetString()));
        Assert.Equal(Assert.Single(response.Headers.GetValues("X-Request-Id")), problem.GetProperty("requestId").GetString());
        Assert.DoesNotContain("private-", problem.GetRawText());
        if (status == HttpStatusCode.BadRequest)
        {
            var errors = problem.GetProperty("errors");
            Assert.NotEmpty(errors.EnumerateObject());
            if (invalidField is not null)
            {
                Assert.NotEmpty(errors.GetProperty(invalidField).EnumerateArray());
            }
        }
    }
}

[ApiController]
[Route("test")]
public sealed class TestController : ControllerBase
{
    [HttpPost]
    public IActionResult Create(TestInput input) => Ok();

    [HttpGet("failure")]
    public IActionResult Fail() => throw new InvalidOperationException($"private-message for {Request.Path}");
}

public sealed class TestInput
{
    [Range(1, 10)]
    public int Quantity { get; set; }
}
