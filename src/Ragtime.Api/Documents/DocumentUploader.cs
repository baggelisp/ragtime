using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

/// <summary>Checks an uploaded file, stores it and queues it for ingestion.</summary>
internal sealed class DocumentUploader(
    RagtimeDbContext database,
    IngestionQueue queue,
    IOptions<DocumentsOptions> options,
    TimeProvider timeProvider)
{
    private const string LockPrefix = "documents:";
    private const int LockTimeoutMilliseconds = 10_000;
    private static readonly Func<Document, DocumentResponse> ToResponse = DocumentResponse.Projection.Compile();

    public async Task<(DocumentResponse? Document, ProblemHttpResult? Problem)> UploadAsync(
        IFormFile file,
        Guid sessionId,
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
        if (!await TryAddAsync(document, cancellationToken)) return (null, DocumentProblems.TooManyFiles());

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
    /// Counts and inserts under a database lock per session, so that parallel uploads cannot pass the file limit.
    /// </summary>
    private Task<bool> TryAddAsync(Document document, CancellationToken cancellationToken) =>
        database.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                database.ChangeTracker.Clear();
                await using var transaction = await database.Database.BeginTransactionAsync(token);
                await LockSessionAsync(document.SessionId!.Value, token);

                // A retry after a lost commit acknowledgement finds the document already there.
                if (await database.Documents.AnyAsync(existing => existing.Id == document.Id, token)) return true;

                var count = await database.Documents.CountAsync(
                    existing => existing.SessionId == document.SessionId,
                    token);
                if (count >= options.Value.MaxFilesPerSession) return false;

                database.Documents.Add(document);
                await database.SaveChangesAsync(token);
                await transaction.CommitAsync(token);

                return true;
            },
            cancellationToken);

    private Task LockSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var resource = $"{LockPrefix}{sessionId:N}";

        return database.Database.ExecuteSqlAsync(
            $"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockTimeout = {LockTimeoutMilliseconds};
            IF @result < 0 THROW 50000, 'Could not lock the session.', 1;
            """,
            cancellationToken);
    }
}
