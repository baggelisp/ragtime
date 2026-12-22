using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ragtime.Api.Collections;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

/// <summary>Checks an uploaded file, stores it and queues it for ingestion.</summary>
internal sealed class DocumentUploader(
    RagtimeDbContext database,
    CollectionStore collections,
    IngestionQueue queue,
    IOptions<DocumentsOptions> options,
    TimeProvider timeProvider)
{
    private static readonly Func<Document, DocumentResponse> ToResponse = DocumentResponse.Projection.Compile();

    public async Task<(DocumentResponse? Document, ProblemHttpResult? Problem)> UploadAsync(
        IFormFile file,
        Guid sessionId,
        Guid? collectionId,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0) return (null, DocumentProblems.FileEmpty());

        var name = DocumentName.Clean(file.FileName);
        var type = DocumentFileTypes.DecideTypeOrNull(name);
        if (type is null) return (null, DocumentProblems.FileTypeNotSupported());

        if (file.Length > options.Value.MaxFileBytes) return (null, DocumentProblems.FileTooLarge());

        var bytes = await ReadAllAsync(file, cancellationToken);
        if (!DocumentFileTypes.MatchesContent(type.Value, bytes))
        {
            return (null, DocumentProblems.FileTypeNotSupported());
        }

        var document = new Document
        {
            Name = name,
            SessionId = sessionId,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        document.Content = new DocumentContent { DocumentId = document.Id, Bytes = bytes };
        var problem = await database.WithDocumentLockAsync(
            sessionId,
            token => TryAddAsync(document, collectionId, token),
            cancellationToken);
        if (problem is not null) return (null, problem);

        queue.Enqueue(document.Id);

        return (ToResponse(document), null);
    }

    private static async Task<byte[]> ReadAllAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var bytes = new byte[file.Length];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(bytes, cancellationToken);

        return bytes;
    }

    /// <summary>
    /// Counts and inserts. It runs under the session's lock, so parallel uploads cannot pass the file limit, and the
    /// default collection is created once.
    /// </summary>
    private async Task<ProblemHttpResult?> TryAddAsync(
        Document document,
        Guid? requestedCollectionId,
        CancellationToken cancellationToken)
    {
        // A retry after a lost commit acknowledgement finds the document already there.
        if (await database.Documents.AnyAsync(existing => existing.Id == document.Id, cancellationToken)) return null;

        var (collectionId, collectionProblem) = await collections.FindUploadTargetAsync(
            requestedCollectionId,
            document.SessionId!.Value,
            cancellationToken);
        if (collectionProblem is not null) return collectionProblem;

        var count = await database.Documents.CountAsync(
            existing => existing.SessionId == document.SessionId,
            cancellationToken);
        if (count >= options.Value.MaxFilesPerSession) return DocumentProblems.TooManyFiles();

        document.CollectionId = collectionId;
        database.Documents.Add(document);
        await database.SaveChangesAsync(cancellationToken);

        return null;
    }
}
