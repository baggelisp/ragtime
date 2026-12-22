using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ragtime.Api.Http;

/// <summary>
/// A generous limit on every API and MCP request of one address, reads and deletes included, so that no one address
/// can keep the database busy.
/// </summary>
internal static class RequestLimits
{
    private const string UnlimitedKey = "unlimited";
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    public static PartitionedRateLimiter<HttpContext> Create() =>
        PartitionedRateLimiter.Create<HttpContext, string>(context =>
        {
            var limits = context.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                return CreatePartition(context, "api", limits.ApiRequestsPerMinute);
            }

            return context.Request.Path.StartsWithSegments("/mcp")
                ? CreatePartition(context, "mcp", limits.McpRequestsPerMinute)
                : RateLimitPartition.GetNoLimiter(UnlimitedKey);
        });

    private static RateLimitPartition<string> CreatePartition(HttpContext context, string area, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(
            $"{area}:{RateLimitExtensions.DecideClientKey(context.Connection.RemoteIpAddress)}",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = Window });
}
