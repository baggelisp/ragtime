using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Ragtime.Api.Http;

namespace Ragtime.Api.Agent;

/// <summary>Agent turns per client address, by hour and by day. The question limits count them as well.</summary>
internal sealed class AgentTurnLimiter : IDisposable
{
    private const int SegmentsPerWindow = 6;
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    private readonly PartitionedRateLimiter<string> _hourly;
    private readonly PartitionedRateLimiter<string> _daily;
    private readonly PartitionedRateLimiter<string> _both;

    public AgentTurnLimiter(IOptions<RateLimitOptions> options)
    {
        _hourly = Create(options.Value.AgentTurnsPerHour, Hour);
        _daily = Create(options.Value.AgentTurnsPerDay, Day);
        _both = PartitionedRateLimiter.CreateChained(_hourly, _daily);
    }

    /// <summary>When it is worth trying again: a sliding window frees some permits with every segment.</summary>
    public static TimeSpan RetryAfter => Hour / SegmentsPerWindow;

    public bool IsAllowed(HttpContext context)
    {
        using var lease = _both.AttemptAcquire(
            RateLimitExtensions.DecideClientKey(context.Connection.RemoteIpAddress));

        return lease.IsAcquired;
    }

    public void Dispose()
    {
        _both.Dispose();
        _hourly.Dispose();
        _daily.Dispose();
    }

    private static PartitionedRateLimiter<string> Create(int permits, TimeSpan window) =>
        PartitionedRateLimiter.Create<string, string>(address =>
            RateLimitPartition.GetSlidingWindowLimiter(address, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                SegmentsPerWindow = SegmentsPerWindow,
            }));
}
