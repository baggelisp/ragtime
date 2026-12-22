using System.Threading.RateLimiting;

namespace Ragtime.Api.Http;

/// <summary>
/// One client's limit in front of a limit that all clients share. A request the client's own limit refuses never
/// reaches the shared one, so a single client cannot use up everybody's budget by being refused.
/// </summary>
internal sealed class ClientAndTotalRateLimiter(ReplenishingRateLimiter client, RateLimiter total)
    : ReplenishingRateLimiter
{
    public override TimeSpan? IdleDuration => client.IdleDuration;

    public override bool IsAutoReplenishing => client.IsAutoReplenishing;

    public override TimeSpan ReplenishmentPeriod => client.ReplenishmentPeriod;

    public override bool TryReplenish() => client.TryReplenish();

    public override RateLimiterStatistics? GetStatistics() => client.GetStatistics();

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        var clientLease = client.AttemptAcquire(permitCount);

        return clientLease.IsAcquired ? DecideLease(clientLease, total.AttemptAcquire(permitCount)) : clientLease;
    }

    // Neither limiter queues, so there is nothing to wait for.
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AttemptAcquireCore(permitCount));

    protected override void Dispose(bool disposing)
    {
        // The shared limiter outlives every client.
        if (disposing) client.Dispose();
    }

    private static RateLimitLease DecideLease(RateLimitLease clientLease, RateLimitLease totalLease) =>
        totalLease.IsAcquired ? clientLease : totalLease;
}
