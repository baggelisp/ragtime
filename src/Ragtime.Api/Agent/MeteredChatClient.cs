using System.Runtime.CompilerServices;
using System.Threading.RateLimiting;
using Microsoft.Extensions.AI;
using Ragtime.Api.Chat;

namespace Ragtime.Api.Agent;

/// <summary>
/// Every model call of one turn goes through here. The request has paid for the first; each further one takes its
/// own place in the daily budget of all visitors. It also adds up the tokens.
/// </summary>
/// <remarks>Never disposed, because that would dispose the model client, which the whole app shares.</remarks>
internal sealed class MeteredChatClient(IChatClient innerClient, RateLimiter dailyBudget)
    : DelegatingChatClient(innerClient)
{
    private int _calls;
    private long? _promptTokens;
    private long? _completionTokens;

    public TokenUsage Usage => new(_promptTokens, _completionTokens);

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        TakeCallOrThrow();

        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            foreach (var usage in update.Contents.OfType<UsageContent>()) Add(usage.Details);

            yield return update;
        }
    }

    private void TakeCallOrThrow()
    {
        if (_calls++ == 0) return;

        using var lease = dailyBudget.AttemptAcquire();
        if (!lease.IsAcquired) throw new AgentLimitException();
    }

    private void Add(UsageDetails details)
    {
        if (details.InputTokenCount is { } input) _promptTokens = (_promptTokens ?? 0) + input;
        if (details.OutputTokenCount is { } output) _completionTokens = (_completionTokens ?? 0) + output;
    }
}
