using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.AI;
using Ragtime.Api.Ai;

namespace Ragtime.Api.Chat;

/// <summary>
/// The answer as server-sent events: <c>token</c>s, the <c>citation</c>s the answer used and <c>done</c>, or
/// <c>error</c> as the last event when generation fails.
/// </summary>
public sealed partial class AnswerStream(
    IChatClient chatClient,
    AiSettings settings,
    AnswerCompletion completion,
    ILogger<AnswerStream> logger)
{
    private const string FailedCode = "generation_failed";

    /// <summary>
    /// Waits for the first words, so that a model which cannot be reached is still an ordinary failed request.
    /// Null when it failed.
    /// </summary>
    public async Task<IAsyncEnumerable<SseItem<object>>?> StartAsync(
        AnswerRequest request,
        CancellationToken cancellationToken)
    {
        var prompt = PromptBuilder.Build(request.Question, request.Passages, request.History);
        var options = new ChatOptions { MaxOutputTokens = settings.MaxOutputTokens };
        var updates = chatClient
            .GetStreamingResponseAsync(prompt, options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        var usage = new TokenUsage(null, null);

        try
        {
            var hasText = false;
            while (!hasText && await updates.MoveNextAsync())
            {
                usage = DecideUsageOrNull(updates.Current) ?? usage;
                hasText = updates.Current.Text.Length > 0;
            }

            return StreamAsync(new StartedAnswer(updates, hasText, usage), request, cancellationToken);
        }
        catch (Exception exception)
        {
            await updates.DisposeAsync();
            if (cancellationToken.IsCancellationRequested) throw;

            LogGenerationFailed(exception);

            return null;
        }
    }

    private async IAsyncEnumerable<SseItem<object>> StreamAsync(
        StartedAnswer started,
        AnswerRequest request,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var (updates, hasUpdate, usage) = started;
        await using var ownedUpdates = updates;
        var answer = new StringBuilder();
        var citations = new CitationCorrector(request.Passages);
        var hasFailed = false;

        // Enumerated by hand, because an iterator cannot yield from inside a try with a catch.
        while (hasUpdate)
        {
            usage = DecideUsageOrNull(updates.Current) ?? usage;

            var token = citations.Push(updates.Current.Text);
            if (token.Length > 0)
            {
                answer.Append(token);
                yield return ChatEvents.Token(token);
            }

            try
            {
                hasUpdate = await updates.MoveNextAsync();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // The visitor left, so there is nobody to tell and nothing went wrong.
                yield break;
            }
            catch (Exception exception)
            {
                LogGenerationFailed(exception);
                hasFailed = true;
                break;
            }
        }

        var rest = citations.Finish();
        if (!hasFailed && rest.Length > 0)
        {
            answer.Append(rest);
            yield return ChatEvents.Token(rest);
        }

        var text = answer.ToString();
        // A content filter, for example, can end a stream without a word. There is no answer to keep then.
        if (hasFailed || string.IsNullOrWhiteSpace(text))
        {
            yield return ChatEvents.Error(FailedCode);
            yield break;
        }

        IReadOnlyList<SseItem<object>> ending;
        try
        {
            ending = await completion.CompleteAsync(
                new FinishedAnswer(
                    request.SessionId,
                    request.ConversationId,
                    request.Question,
                    text,
                    request.Passages,
                    usage),
                cancellationToken);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            yield break;
        }

        foreach (var item in ending) yield return item;
    }

    private static TokenUsage? DecideUsageOrNull(ChatResponseUpdate update)
    {
        var details = update.Contents.OfType<UsageContent>().LastOrDefault()?.Details;

        return details is null ? null : new TokenUsage(details.InputTokenCount, details.OutputTokenCount);
    }

    // The question is left out on purpose: what visitors ask does not belong in the logs.
    [LoggerMessage(LogLevel.Error, "The model failed while answering.")]
    private partial void LogGenerationFailed(Exception exception);

    /// <param name="HasUpdate">Whether the current update is still to be sent.</param>
    private sealed record StartedAnswer(
        IAsyncEnumerator<ChatResponseUpdate> Updates,
        bool HasUpdate,
        TokenUsage Usage);
}
