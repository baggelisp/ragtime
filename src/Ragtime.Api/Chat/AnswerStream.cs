using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.AI;
using Ragtime.Api.Ai;
using Ragtime.Api.Conversations;

namespace Ragtime.Api.Chat;

/// <summary>
/// The answer as server-sent events: <c>token</c>s, the <c>citation</c>s the answer used and <c>done</c>, or
/// <c>error</c> as the last event when generation fails.
/// </summary>
public sealed partial class AnswerStream(
    IChatClient chatClient,
    AiSettings settings,
    ConversationStore conversations,
    ILogger<AnswerStream> logger)
{
    private const string TokenEventName = "token";
    private const string CitationEventName = "citation";
    private const string DoneEventName = "done";
    private const string ErrorEventName = "error";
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
        var hasFailed = false;

        // Enumerated by hand, because an iterator cannot yield from inside a try with a catch.
        while (hasUpdate)
        {
            usage = DecideUsageOrNull(updates.Current) ?? usage;

            var token = updates.Current.Text;
            if (token.Length > 0)
            {
                answer.Append(token);
                yield return new SseItem<object>(new TokenEvent(token), TokenEventName);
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

        var text = answer.ToString();
        // A content filter, for example, can end a stream without a word. There is no answer to keep then.
        if (hasFailed || string.IsNullOrWhiteSpace(text))
        {
            yield return new SseItem<object>(new ErrorEvent(FailedCode), ErrorEventName);
            yield break;
        }

        CitationEvent[] citations =
        [
            .. CitationParser.Parse(text, request.Passages.Count)
                .Select(index => CreateCitation(index, request.Passages[index - 1])),
        ];

        // Stored before anything says the answer is complete, so that it can be read back right away.
        Guid? conversationId;
        try
        {
            conversationId = await conversations.SaveOrNullAsync(
                new FinishedExchange(request.SessionId, request.ConversationId, request.Question, text, citations),
                cancellationToken);
        }
        catch (Exception) when (cancellationToken.IsCancellationRequested)
        {
            yield break;
        }

        foreach (var citation in citations) yield return new SseItem<object>(citation, CitationEventName);

        yield return new SseItem<object>(new DoneEvent(usage, conversationId), DoneEventName);
    }

    private static TokenUsage? DecideUsageOrNull(ChatResponseUpdate update)
    {
        var details = update.Contents.OfType<UsageContent>().LastOrDefault()?.Details;

        return details is null ? null : new TokenUsage(details.InputTokenCount, details.OutputTokenCount);
    }

    private static CitationEvent CreateCitation(int index, Passage passage) =>
        new(index, passage.DocumentId, passage.DocumentName, passage.ChunkId, PassagePreview.Create(passage.Text));

    // The question is left out on purpose: what visitors ask does not belong in the logs.
    [LoggerMessage(LogLevel.Error, "The model failed while answering.")]
    private partial void LogGenerationFailed(Exception exception);

    /// <param name="HasUpdate">Whether the current update is still to be sent.</param>
    private sealed record StartedAnswer(
        IAsyncEnumerator<ChatResponseUpdate> Updates,
        bool HasUpdate,
        TokenUsage Usage);
}
