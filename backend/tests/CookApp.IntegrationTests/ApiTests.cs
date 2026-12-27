using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CookApp.IntegrationTests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetVersionedRootReturnsApiNameAsJson()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/api/v1", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(Assert.Single(response.Headers.GetValues("X-Request-Id")));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal("CookApp.Api", body.GetProperty("name").GetString());
    }

    [Fact]
    public async Task HttpRequestRedirectsToConfiguredHttpsPort()
    {
        await using var api = factory.WithWebHostBuilder(builder => builder.UseSetting("HTTPS_PORT", "7443"));
        using var client = api.CreateClient(new() { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/api/v1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal(new Uri("https://localhost:7443/api/v1"), response.Headers.Location);
    }

    [Fact]
    public async Task OpenApiDescribesVersionedRoutes()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var document = await client.GetFromJsonAsync<JsonElement>("/openapi/v1.json", TestContext.Current.CancellationToken);

        Assert.Equal("v1", document.GetProperty("info").GetProperty("version").GetString());
        var paths = document.GetProperty("paths").EnumerateObject().ToArray();
        Assert.All(paths, path => Assert.StartsWith("/api/v1", path.Name));
        var root = Assert.Single(paths, path => path.Name.TrimEnd('/') == "/api/v1");
        var responses = root.Value.GetProperty("get").GetProperty("responses");
        Assert.True(responses.TryGetProperty("200", out _));
        Assert.True(responses.TryGetProperty("500", out _));
    }

    [Theory]
    [InlineData("Development", "http://localhost:5173", true)]
    [InlineData("Development", "http://localhost:5174", false)]
    [InlineData("Production", "http://localhost:5173", false)]
    [InlineData("Production", "https://frontend.example", true)]
    [InlineData("Production", "https://frontend.example.evil", false)]
    public async Task CorsPreflightRequiresExactAllowedOrigin(string environment, string origin, bool allowed)
    {
        await using var api = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            if (environment == "Production")
            {
                builder.UseSetting("Cors:AllowedOrigins:0", "https://frontend.example");
            }
        });
        using var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(allowed, response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        if (allowed)
        {
            Assert.Equal(origin, Assert.Single(values!));
            Assert.Contains("authorization", response.Headers.GetValues("Access-Control-Allow-Headers").Single(),
                StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ProductionWithoutAllowedOriginsDoesNotEnableCorsForDevServer()
    {
        await using var api = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:5173");

        using var response = await client.GetAsync("/api/v1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}
