using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Ragtime.Api.Http;

namespace Ragtime.Api.Mcp;

/// <summary>
/// The hourly question limit, counted per tool call. An endpoint policy would also count the handshake and the tool
/// list, which every client sends on each connection.
/// </summary>
internal sealed class ToolCallLimiter(IOptions<RateLimitOptions> options, DailyLimits dailyLimits) : IDisposable
{
    private const int SegmentsPerWindow = 6;
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private readonly PartitionedRateLimiter<HttpContext> _limiter = PartitionedRateLimiter.Create<HttpContext, string>(
        context => RateLimitPartition.GetSlidingWindowLimiter(
            RateLimitExtensions.DecideClientKey(context.Connection.RemoteIpAddress),
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = options.Value.QuestionsPerHour,
                Window = Window,
                SegmentsPerWindow = SegmentsPerWindow,
            }));

    public bool IsAllowed(HttpContext context)
    {
        using var lease = _limiter.AttemptAcquire(context);

        if (!lease.IsAcquired) return false;

        // Asked last, so a client over its own limit does not use up what is left for everyone.
        using var totalLease = dailyLimits.Questions.AttemptAcquire();

        return totalLease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
