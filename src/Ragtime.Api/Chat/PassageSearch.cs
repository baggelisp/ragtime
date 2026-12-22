using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Ragtime.Api.Ai;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Chat;

/// <summary>Vector search over the documents the query may see, closest passage first.</summary>
public sealed class PassageSearch(
    RagtimeDbContext database,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    AiSettings settings)
{
    private const string DistanceMetric = "cosine";

    public async Task<IReadOnlyList<Passage>> FindAsync(PassageQuery query, CancellationToken cancellationToken)
    {
        var embedding = await embeddingGenerator.GenerateVectorAsync(query.Text, cancellationToken: cancellationToken);
        var vector = new SqlVector<float>(embedding);

        return await database.Chunks
            .AsNoTracking()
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
}
