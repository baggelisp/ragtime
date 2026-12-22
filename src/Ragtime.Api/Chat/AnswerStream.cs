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
public sealed partial class AnswerStream(IChatClient chatClient, AiSettings settings, ILogger<AnswerStream> logger)
{
    private const string TokenEventName = "token";
    private const string CitationEventName = "citation";
    private const string DoneEventName = "done";
    private const string ErrorEventName = "error";
    private const string FailedCode = "generation_failed";

    public async IAsyncEnumerable<SseItem<object>> StreamAsync(
        string question,
        IReadOnlyList<Passage> passages,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var answer = new StringBuilder();
        var usage = new TokenUsage(null, null);
        var hasFailed = false;
        var options = new ChatOptions { MaxOutputTokens = settings.MaxOutputTokens };

        await using var updates = chatClient
            .GetStreamingResponseAsync(PromptBuilder.Build(question, passages), options, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);

        // Enumerated by hand, because an iterator cannot yield from inside a try with a catch.
        while (true)
        {
            try
            {
                if (!await updates.MoveNextAsync()) break;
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

            usage = DecideUsageOrNull(updates.Current) ?? usage;

            var text = updates.Current.Text;
            if (text.Length == 0) continue;

            answer.Append(text);
            yield return new SseItem<object>(new TokenEvent(text), TokenEventName);
        }

        if (hasFailed)
        {
            yield return new SseItem<object>(new ErrorEvent(FailedCode), ErrorEventName);
            yield break;
        }

        foreach (var index in CitationParser.Parse(answer.ToString(), passages.Count))
        {
            yield return new SseItem<object>(CreateCitation(index, passages[index - 1]), CitationEventName);
        }

        yield return new SseItem<object>(new DoneEvent(usage), DoneEventName);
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
}
