using System.Net.ServerSentEvents;
using Ragtime.Api.Conversations;

namespace Ragtime.Api.Chat;

/// <summary>What ends every successful answer: it is stored, then its citations and <c>done</c> are sent.</summary>
public sealed class AnswerCompletion(ConversationStore conversations)
{
    internal async Task<IReadOnlyList<SseItem<object>>> CompleteAsync(
        FinishedAnswer answer,
        CancellationToken cancellationToken)
    {
        CitationEvent[] citations =
        [
            .. CitationParser.Parse(answer.Text, answer.Passages.Count)
                .Select(index => CreateCitation(index, answer.Passages[index - 1])),
        ];

        // Stored before anything says the answer is complete, so that it can be read back right away.
        var conversationId = await conversations.SaveOrNullAsync(
            new FinishedExchange(
                answer.SessionId,
                answer.ConversationId,
                answer.Question,
                answer.Text,
                citations),
            cancellationToken);

        return [.. citations.Select(ChatEvents.Citation), ChatEvents.Done(answer.Usage, conversationId)];
    }

    private static CitationEvent CreateCitation(int index, Passage passage) =>
        new(index, passage.DocumentId, passage.DocumentName, passage.ChunkId, PassagePreview.Create(passage.Text));
}
