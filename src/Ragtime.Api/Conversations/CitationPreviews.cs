using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Chat;
using Ragtime.Api.Data;

namespace Ragtime.Api.Conversations;

/// <summary>
/// Stored citations quote their documents, and a deleted document must not be quoted any more. The rest of a
/// citation stays, so that the answer keeps its numbers.
/// </summary>
internal static class CitationPreviews
{
    /// <summary>Removes from storage the previews of documents that are gone.</summary>
    public static async Task DropDeletedAsync(
        RagtimeDbContext database,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var messages = await database.Conversations
            .Where(conversation => conversation.SessionId == sessionId)
            .SelectMany(conversation => conversation.Messages)
            .Select(message => new { message.Id, message.Citations })
            .ToListAsync(cancellationToken);
        var stored = messages.ConvertAll(message => message.Citations);
        var kept = await ReadAsync(database, stored, cancellationToken);

        foreach (var (message, citations) in messages.Zip(kept))
        {
            var json = JsonSerializer.Serialize(citations, JsonSerializerOptions.Web);
            if (json == message.Citations) continue;

            await database.Messages
                .Where(candidate => candidate.Id == message.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(candidate => candidate.Citations, json),
                    cancellationToken);
        }
    }

    /// <summary>The citations of each stored answer, without the previews of documents that are gone.</summary>
    public static async Task<IReadOnlyList<CitationEvent[]>> ReadAsync(
        RagtimeDbContext database,
        IReadOnlyList<string> stored,
        CancellationToken cancellationToken)
    {
        CitationEvent[][] answers =
        [
            .. stored.Select(json =>
                JsonSerializer.Deserialize<CitationEvent[]>(json, JsonSerializerOptions.Web) ?? []),
        ];
        var cited = answers.SelectMany(citations => citations).Select(citation => citation.DocumentId).Distinct();
        var existing = await database.Documents
            .Where(document => cited.Contains(document.Id))
            .Select(document => document.Id)
            .ToHashSetAsync(cancellationToken);

        return
        [
            .. answers.Select(citations => citations
                .Select(citation => existing.Contains(citation.DocumentId)
                    ? citation
                    : citation with { Preview = string.Empty })
                .ToArray()),
        ];
    }
}
