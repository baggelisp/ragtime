using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace Ragtime.Api.Http;

/// <summary>What all clients together may use in a day, which bounds what the models can cost.</summary>
internal sealed class DailyLimits(IOptions<RateLimitOptions> options) : IDisposable
{
    private static readonly TimeSpan Window = TimeSpan.FromDays(1);

    public RateLimiter Questions { get; } = Create(options.Value.QuestionsPerDayTotal);

    public RateLimiter Uploads { get; } = Create(options.Value.UploadsPerDayTotal);

    public void Dispose()
    {
        Questions.Dispose();
        Uploads.Dispose();
    }

    private static FixedWindowRateLimiter Create(int permits) =>
        new(new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = Window });
}
