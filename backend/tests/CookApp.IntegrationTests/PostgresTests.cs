using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CookApp.IntegrationTests;

public class PostgresTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    public static bool ShouldTestPostgres =>
        Environment.GetEnvironmentVariable("CI") == "true" ||
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ConnectionStrings__CookApp"));

    [Fact]
    public async Task DataSourceUsesConfiguredConnectionString()
    {
        await using var api = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:CookApp", "Host=localhost;Port=55432;Database=test_db"));

        var source = api.Services.GetRequiredService<NpgsqlDataSource>();
        var settings = new NpgsqlConnectionStringBuilder(source.ConnectionString);

        Assert.Equal(55432, settings.Port);
        Assert.Equal("test_db", settings.Database);
        Assert.Same(source, api.Services.GetRequiredService<NpgsqlDataSource>());
    }

    [Fact]
    public async Task MissingConnectionStringReportsEnvironmentVariable()
    {
        await using var api = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:CookApp", ""));

        var error = Assert.Throws<InvalidOperationException>(() =>
            api.Services.GetRequiredService<NpgsqlDataSource>());

        Assert.Contains("ConnectionStrings__CookApp", error.Message);
    }

    [Fact(Skip = "Set ConnectionStrings__CookApp to test PostgreSQL.", SkipUnless = nameof(ShouldTestPostgres))]
    public async Task ApiCanQueryPostgres()
    {
        var source = factory.Services.GetRequiredService<NpgsqlDataSource>();
        await using var command = source.CreateCommand("SELECT 1");

        Assert.Equal(1, await command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Host=127.0.0.1;Port=1;Database=cookapp;Password=private-password;Timeout=1")]
    public async Task MissingOrUnreachableDatabaseOnlyFailsReadiness(string connectionString)
    {
        await using var api = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:CookApp", connectionString));
        using var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = TestContext.Current.CancellationToken;

        using var live = await client.GetAsync("/health/live", token);
        using var ready = await client.GetAsync("/health/ready", token);

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("application/problem+json", ready.Content.Headers.ContentType?.MediaType);
        var problem = await ready.Content.ReadFromJsonAsync<JsonElement>(token);
        Assert.Equal(503, problem.GetProperty("status").GetInt32());
        Assert.Equal(Assert.Single(ready.Headers.GetValues("X-Request-Id")), problem.GetProperty("requestId").GetString());
        Assert.DoesNotContain("private-password", problem.GetRawText());
    }

    [Fact(Skip = "Set ConnectionStrings__CookApp to test PostgreSQL.", SkipUnless = nameof(ShouldTestPostgres))]
    public async Task ReadyWhenPostgresIsReachable()
    {
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
