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
        var collectionIds = query.CollectionIds?.ToArray();
        if (collectionIds is []) return [];

        var vector = new SqlVector<float>(await EmbedAsync(query.Text, cancellationToken));
        var chunks = database.Chunks.AsNoTracking();
        if (collectionIds is not null)
        {
            chunks = chunks.Where(chunk => collectionIds.Contains(chunk.Document!.CollectionId));
        }

        return await chunks
            .Where(chunk => chunk.Document!.Status == DocumentStatus.Ready
                && chunk.Document.EmbeddingModel == settings.EmbeddingModel
                && (query.IncludesEverySession
                    || chunk.Document.SessionId == null
                    || chunk.Document.SessionId == query.SessionId))
            .OrderBy(chunk => EF.Functions.VectorDistance(DistanceMetric, chunk.Embedding, vector))
            .Take(query.Count)
            .Select(chunk => new Passage(chunk.DocumentId, chunk.Document!.Name, chunk.Id, chunk.Text))
            .ToListAsync(cancellationToken);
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
