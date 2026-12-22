using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Ragtime.Api.Data;

internal sealed class DatabaseHealthCheck(RagtimeDbContext database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (await database.Database.CanConnectAsync(cancellationToken)) return HealthCheckResult.Healthy();

        return HealthCheckResult.Unhealthy("The database is not reachable.");
    }
}
