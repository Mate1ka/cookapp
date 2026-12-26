using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CookApp.IntegrationTests;

public class PostgresTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    public static bool IsConfigured =>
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

    [Fact(Skip = "Set ConnectionStrings__CookApp to test PostgreSQL.", SkipUnless = nameof(IsConfigured))]
    public async Task ApiCanQueryPostgres()
    {
        var source = factory.Services.GetRequiredService<NpgsqlDataSource>();
        await using var command = source.CreateCommand("SELECT 1");

        Assert.Equal(1, await command.ExecuteScalarAsync(TestContext.Current.CancellationToken));
    }
}
