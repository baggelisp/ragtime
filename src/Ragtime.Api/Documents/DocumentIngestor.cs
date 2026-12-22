using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Ragtime.Api.Ai;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

/// <summary>Turns the uploaded bytes of one document into embedded chunks.</summary>
internal sealed class DocumentIngestor(
    RagtimeDbContext database,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    TextChunker chunker,
    IsolatedTextExtractor textExtractor,
    AiSettings aiSettings)
{
    private const int EmbeddingBatchSize = 16;
    private const int MaxAttempts = 3;

    /// <summary>Does nothing when the document is gone or no longer waiting.</summary>
    public async Task IngestAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var upload = await database.Documents
            .AsNoTracking()
            .Where(document => document.Id == documentId && document.Status == DocumentStatus.Processing)
            .Select(document => new
            {
                document.Name,
                document.IngestionAttempts,
                Bytes = document.Content == null ? null : document.Content.Bytes,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (upload is null) return;

        var type = DocumentFileTypes.DecideTypeOrNull(upload.Name);
        if (upload.Bytes is null || type is null || upload.IngestionAttempts >= MaxAttempts)
        {
            await MarkFailedAsync(documentId, DocumentFailureCodes.IngestionFailed, cancellationToken);
            return;
        }

        await CountAttemptAsync(documentId, cancellationToken);

        string text;
        try
        {
            text = await textExtractor.ExtractAsync(new DocumentFile(type.Value, upload.Bytes), cancellationToken);
        }
        catch (ExtractionException exception)
        {
            await MarkFailedAsync(documentId, exception.FailureCode, cancellationToken);
            return;
        }

        var passages = new Passages(documentId, upload.Name, chunker.Split(text));
        var chunks = await EmbedAsync(passages, cancellationToken);
        await StoreAsync(documentId, chunks, cancellationToken);
    }

    public Task MarkFailedAsync(Guid documentId, string failureCode, CancellationToken cancellationToken) =>
        InTransactionAsync(
            async token =>
            {
                await database.Documents
                    .Where(document => document.Id == documentId && document.Status == DocumentStatus.Processing)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(document => document.Status, DocumentStatus.Failed)
                            .SetProperty(document => document.FailureCode, failureCode),
                        token);
                await DeleteContentAsync(documentId, token);
            },
            cancellationToken);

    /// <summary>Saved before any parsing, which might take the whole app down.</summary>
    private Task<int> CountAttemptAsync(Guid documentId, CancellationToken cancellationToken) =>
        database.Documents
            .Where(document => document.Id == documentId && document.Status == DocumentStatus.Processing)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    document => document.IngestionAttempts,
                    document => document.IngestionAttempts + 1),
                cancellationToken);

    private async Task<List<Chunk>> EmbedAsync(Passages passages, CancellationToken cancellationToken)
    {
        var (documentId, name, texts) = passages;
        var chunks = new List<Chunk>(texts.Count);
        foreach (var batch in texts.Chunk(EmbeddingBatchSize))
        {
            // The name gives a passage context that its own words often lack.
            var embeddings = await embeddingGenerator.GenerateAsync(
                batch.Select(text => $"{name}\n\n{text}"),
                cancellationToken: cancellationToken);

            foreach (var (text, embedding) in batch.Zip(embeddings))
            {
                chunks.Add(new Chunk
                {
                    DocumentId = documentId,
                    Index = chunks.Count,
                    Text = text,
                    Embedding = new SqlVector<float>(embedding.Vector),
                });
            }
        }

        return chunks;
    }

    private Task StoreAsync(Guid documentId, List<Chunk> chunks, CancellationToken cancellationToken) =>
        InTransactionAsync(
            async token =>
            {
                // Updating first locks the row, so the document cannot be deleted while its chunks are written.
                var updated = await database.Documents
                    .Where(document => document.Id == documentId && document.Status == DocumentStatus.Processing)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(document => document.Status, DocumentStatus.Ready)
                            .SetProperty(document => document.FailureCode, (string?)null)
                            .SetProperty(document => document.EmbeddingModel, aiSettings.EmbeddingModel),
                        token);
                if (updated == 0) return;

                await database.Chunks.Where(chunk => chunk.DocumentId == documentId).ExecuteDeleteAsync(token);
                database.Chunks.AddRange(chunks);
                await database.SaveChangesAsync(token);
                await DeleteContentAsync(documentId, token);
            },
            cancellationToken);

    private Task<int> DeleteContentAsync(Guid documentId, CancellationToken cancellationToken) =>
        database.DocumentContents
            .Where(content => content.DocumentId == documentId)
            .ExecuteDeleteAsync(cancellationToken);

    private Task InTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                database.ChangeTracker.Clear();
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                await work(token);
                await transaction.CommitAsync(token);
            },
            cancellationToken);

    private sealed record Passages(Guid DocumentId, string DocumentName, IReadOnlyList<string> Texts);
}
