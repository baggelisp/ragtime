using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Ragtime.Api.Http;

namespace Ragtime.Api.Agent;

/// <summary>Agent turns per client address and hour. The endpoint's question limit counts them as well.</summary>
internal sealed class AgentTurnLimiter(IOptions<RateLimitOptions> options) : IDisposable
{
    private const int SegmentsPerWindow = 6;
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private readonly PartitionedRateLimiter<HttpContext> _limiter = PartitionedRateLimiter.Create<HttpContext, string>(
        context => RateLimitPartition.GetSlidingWindowLimiter(
            RateLimitExtensions.DecideClientKey(context.Connection.RemoteIpAddress),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = options.Value.AgentTurnsPerHour,
                Window = Window,
                SegmentsPerWindow = SegmentsPerWindow,
            }));

    /// <summary>A sliding window frees some permits with every segment.</summary>
    public static TimeSpan RetryAfter => Window / SegmentsPerWindow;

    public bool IsAllowed(HttpContext context)
    {
        using var lease = _limiter.AttemptAcquire(context);

        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
