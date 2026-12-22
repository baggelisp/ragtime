using Microsoft.EntityFrameworkCore;

namespace Ragtime.Api.Data;

public static class DataServiceCollectionExtensions
{
    private const string ConnectionStringName = "ragtime";

    public static IHostApplicationBuilder AddRagtimeData(this IHostApplicationBuilder builder)
    {
        builder.Services.AddDbContext<RagtimeDbContext>(options => options.UseSqlServer(
            builder.Configuration.GetConnectionString(ConnectionStringName),
            sqlServer => sqlServer.EnableRetryOnFailure()));

        builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        return builder;
    }

    /// <summary>Applies pending migrations. EF takes a database lock, so parallel replicas are safe.</summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<RagtimeDbContext>().Database;

        await database.MigrateAsync(app.Lifetime.ApplicationStopping);
    }
}
