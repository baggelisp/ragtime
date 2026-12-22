using System.Threading.RateLimiting;

namespace Ragtime.Api.Http;

/// <summary>
/// One address's hourly and daily limit in front of the daily limit all addresses share. A request the address's own
/// limits refuse never reaches the shared one, so one address cannot use up everybody's budget.
/// </summary>
internal sealed class AddressBudget : IDisposable
{
    private const int SegmentsPerWindow = 6;
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);
    private static readonly TimeSpan Day = TimeSpan.FromDays(1);

    private readonly PartitionedRateLimiter<string> _hourly;
    private readonly PartitionedRateLimiter<string> _daily;
    private readonly PartitionedRateLimiter<string> _own;
    private readonly RateLimiter _total;

    public AddressBudget(int perHour, int perDay, RateLimiter total)
    {
        _hourly = PartitionedRateLimiter.Create<string, string>(address =>
            RateLimitPartition.GetSlidingWindowLimiter(address, _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = perHour,
                Window = Hour,
                SegmentsPerWindow = SegmentsPerWindow,
            }));
        _daily = PartitionedRateLimiter.Create<string, string>(address =>
            RateLimitPartition.GetFixedWindowLimiter(
                address,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = perDay, Window = Day }));
        _own = PartitionedRateLimiter.CreateChained(_hourly, _daily);
        _total = total;
    }

    public RateLimitLease Acquire(string address)
    {
        var own = _own.AttemptAcquire(address);
        if (!own.IsAcquired) return own;

        var total = _total.AttemptAcquire();

        return total.IsAcquired ? own : total;
    }

    public void Dispose()
    {
        _own.Dispose();
        _hourly.Dispose();
        _daily.Dispose();
    }
}
