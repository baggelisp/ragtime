using Microsoft.Extensions.Options;

namespace Ragtime.Api.Http;

/// <summary>What each address may spend, shared by every way of asking.</summary>
internal sealed class AddressBudgets(IOptions<RateLimitOptions> options, DailyLimits dailyLimits) : IDisposable
{
    public AddressBudget Questions { get; } = new(
        options.Value.QuestionsPerHour,
        options.Value.QuestionsPerDay,
        dailyLimits.Questions);

    public AddressBudget Uploads { get; } = new(
        options.Value.UploadsPerHour,
        options.Value.UploadsPerDay,
        dailyLimits.Uploads);

    public void Dispose()
    {
        Questions.Dispose();
        Uploads.Dispose();
    }
}
