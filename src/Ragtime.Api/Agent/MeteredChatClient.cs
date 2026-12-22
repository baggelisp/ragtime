using System.Runtime.CompilerServices;
using Microsoft.Extensions.AI;
using Ragtime.Api.Chat;

namespace Ragtime.Api.Agent;

/// <summary>
/// Every model call of one turn goes through here: each takes its place in the daily calls of all agent turns, and
/// the tokens are added up.
/// </summary>
/// <remarks>Never disposed, because that would dispose the model client, which the whole app shares.</remarks>
internal sealed class MeteredChatClient(IChatClient innerClient, AgentBudget budget)
    : DelegatingChatClient(innerClient)
{
    private long? _promptTokens;
    private long? _completionTokens;

    public TokenUsage Usage => new(_promptTokens, _completionTokens);

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (!budget.TryTakeModelCall()) throw new AgentLimitException();

        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken))
        {
            foreach (var usage in update.Contents.OfType<UsageContent>()) Add(usage.Details);

            yield return update;
        }
    }

    private void Add(UsageDetails details)
    {
        if (details.InputTokenCount is { } input) _promptTokens = (_promptTokens ?? 0) + input;
        if (details.OutputTokenCount is { } output) _completionTokens = (_completionTokens ?? 0) + output;
    }
}
