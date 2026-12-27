using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace CookApp.Infrastructure;

public static class PostgresServiceCollectionExtensions
{
    public static IServiceCollection AddPostgres(this IServiceCollection services, string? connectionString)
    {
        return services.AddSingleton(_ =>
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Set the ConnectionStrings__CookApp environment variable.");
            }

            return NpgsqlDataSource.Create(connectionString);
        });
    }
}
