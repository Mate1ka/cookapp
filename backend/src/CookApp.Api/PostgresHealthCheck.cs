using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace CookApp.Api;

internal sealed class PostgresHealthCheck(IServiceProvider services) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            // Resolve here so a missing or invalid connection string also means "not ready".
            var source = services.GetRequiredService<NpgsqlDataSource>();
            await using var command = source.CreateCommand("SELECT 1");
            return await command.ExecuteScalarAsync(cancellationToken) is 1
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy();
        }
        catch (Exception error)
        {
            return HealthCheckResult.Unhealthy(error.GetType().Name);
        }
    }
}
