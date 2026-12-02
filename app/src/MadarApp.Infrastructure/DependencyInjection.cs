using Azure.Core;
using Azure.Identity;
using MadarApp.Application.Common;
using MadarApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MadarApp.Infrastructure;

public static class DependencyInjection
{
    private static readonly TokenRequestContext DatabaseScope =
        new(["https://ossrdbms-aad.database.windows.net/.default"]);

    private static readonly TokenCredential Credential = new DefaultAzureCredential();

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool allowDatabasePassword)
    {
        var connection = new NpgsqlConnectionStringBuilder(configuration.GetConnectionString("appdb"));
        var hasPassword = !string.IsNullOrEmpty(connection.Password);
        if (hasPassword && !allowDatabasePassword)
        {
            throw new InvalidOperationException("The database must use the managed identity, not a password.");
        }

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connection.ConnectionString, npgsql =>
        {
            npgsql.MigrationsHistoryTable("__EFMigrationsHistory", AppDbContext.Schema);
            // Design-time tools have no host and never connect.
            if (!hasPassword && !string.IsNullOrEmpty(connection.Host))
            {
                npgsql.ConfigureDataSource(UseManagedIdentity);
            }
        }));
        services.AddScoped<IAppDbContext>(provider => provider.GetRequiredService<AppDbContext>());
        return services;
    }

    // The credential caches tokens, and a cached one can be close to expiry, so ask again often.
    private static void UseManagedIdentity(NpgsqlDataSourceBuilder source) =>
        source.UsePeriodicPasswordProvider(
            async (_, cancellationToken) => (await Credential.GetTokenAsync(DatabaseScope, cancellationToken)).Token,
            successRefreshInterval: TimeSpan.FromMinutes(4),
            failureRefreshInterval: TimeSpan.FromSeconds(5));
}
