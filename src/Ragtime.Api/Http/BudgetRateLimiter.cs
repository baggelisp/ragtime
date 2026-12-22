using System.Threading.RateLimiting;

namespace Ragtime.Api.Http;

/// <summary>Lets an endpoint policy spend from an <see cref="AddressBudget"/>, which keeps the counts.</summary>
internal sealed class BudgetRateLimiter(AddressBudget budget, string address) : RateLimiter
{
    // Nothing is counted here, so the middleware may drop this instance whenever it likes.
    public override TimeSpan? IdleDuration => TimeSpan.MaxValue;

    public override RateLimiterStatistics? GetStatistics() => null;

    protected override RateLimitLease AttemptAcquireCore(int permitCount) => budget.Acquire(address);

    // Nothing queues, so there is nothing to wait for.
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken) =>
        ValueTask.FromResult(AttemptAcquireCore(permitCount));
}
