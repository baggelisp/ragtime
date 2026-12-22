using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Ragtime.Api.Http;

namespace Ragtime.Api.Mcp;

/// <summary>
/// The limits of tool calls, counted per call. An endpoint policy would also count the handshake and the tool list,
/// which every client sends on each connection.
/// </summary>
internal sealed class ToolCallLimiter(
    IOptions<RateLimitOptions> options,
    AddressBudgets budgets,
    IHttpContextAccessor httpContextAccessor) : IDisposable
{
    private const int SegmentsPerWindow = 6;
    private static readonly TimeSpan Window = TimeSpan.FromHours(1);

    private readonly PartitionedRateLimiter<string> _calls = PartitionedRateLimiter.Create<string, string>(
        address => RateLimitPartition.GetSlidingWindowLimiter(
            address,
            _ => new SlidingWindowRateLimiterOptions
            {
                PermitLimit = options.Value.McpToolCallsPerHour,
                Window = Window,
                SegmentsPerWindow = SegmentsPerWindow,
            }));

    public bool IsCallAllowed()
    {
        using var lease = _calls.AttemptAcquire(Address);

        return lease.IsAcquired;
    }

    /// <summary>For a call that reaches a model: a question like those asked in the web app.</summary>
    public bool IsQuestionAllowed()
    {
        using var lease = budgets.Questions.Acquire(Address);

        return lease.IsAcquired;
    }

    public void Dispose() => _calls.Dispose();

    private string Address => RateLimitExtensions.DecideClientKey(
        httpContextAccessor.HttpContext!.Connection.RemoteIpAddress);
}
