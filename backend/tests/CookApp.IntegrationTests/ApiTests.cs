using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CookApp.IntegrationTests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GetRootReturnsApiNameAsJson()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/", cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.Equal("CookApp.Api", body.GetProperty("name").GetString());
    }

    [Fact]
    public async Task HttpRequestRedirectsToConfiguredHttpsPort()
    {
        await using var api = factory.WithWebHostBuilder(builder => builder.UseSetting("HTTPS_PORT", "7443"));
        using var client = api.CreateClient(new() { AllowAutoRedirect = false });
        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal(new Uri("https://localhost:7443/"), response.Headers.Location);
    }
}
