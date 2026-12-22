using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Ragtime.Api.Ai;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Chat;

/// <summary>Vector search over the documents the query may see, closest passage first.</summary>
public sealed partial class PassageSearch(
    RagtimeDbContext database,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    AiSettings settings,
    ILogger<PassageSearch> logger)
{
    private const string DistanceMetric = "cosine";

    public async Task<IReadOnlyList<Passage>> FindAsync(PassageQuery query, CancellationToken cancellationToken)
    {
        if (query.CollectionIds is { Count: 0 }) return [];

        var vector = new SqlVector<float>(await EmbedAsync(query.Text, cancellationToken));

        return await Searchable(query)
            .SelectMany(document => document.Chunks)
            .OrderBy(chunk => EF.Functions.VectorDistance(DistanceMetric, chunk.Embedding, vector))
            .Take(query.Count)
            .Select(chunk => new Passage(chunk.DocumentId, chunk.Document!.Name, chunk.Id, chunk.Text))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// The documents the query may see. Everything that reads documents for an answer goes through here, so that
    /// there is one definition of what a visitor can reach.
    /// </summary>
    internal IQueryable<Document> Searchable(PassageQuery query)
    {
        var documents = database.Documents
            .AsNoTracking()
            .Where(document => document.Status == DocumentStatus.Ready
                && document.EmbeddingModel == settings.EmbeddingModel
                && (query.IncludesEverySession
                    || document.SessionId == null
                    || document.SessionId == query.SessionId));
        var collectionIds = query.CollectionIds?.ToArray();

        return collectionIds is null
            ? documents
            : documents.Where(document => collectionIds.Contains(document.CollectionId));
    }

    private async Task<ReadOnlyMemory<float>> EmbedAsync(string text, CancellationToken cancellationToken)
    {
        try
        {
            return await embeddingGenerator.GenerateVectorAsync(text, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogEmbeddingFailed(exception);
            throw new ModelUnavailableException(exception);
        }
    }

    // The query is left out on purpose: what visitors ask does not belong in the logs.
    [LoggerMessage(LogLevel.Error, "The model failed while embedding a query.")]
    private partial void LogEmbeddingFailed(Exception exception);
}
