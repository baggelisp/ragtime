using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Ragtime.Api.Collections;
using Ragtime.Api.Conversations;
using Ragtime.Api.Data;
using Ragtime.Api.Http;
using Ragtime.Api.Sessions;

namespace Ragtime.Api.Documents;

public static class DocumentsEndpoints
{
    public static IEndpointRouteBuilder MapDocumentsEndpoints(this IEndpointRouteBuilder routes)
    {
        var documents = routes.MapGroup("/api/documents").WithTags("Documents");

        documents.MapGet("/", ListDocumentsAsync);
        documents.MapPost("/", UploadDocumentAsync)
            .RequireRateLimiting(RateLimitPolicies.Uploads)
            .Produces<DocumentResponse>(StatusCodes.Status202Accepted);
        documents.MapDelete("/{id:guid}", DeleteDocumentAsync);
        documents.MapGet("/{documentId:guid}/chunks/{chunkId:guid}", GetPassageAsync);

        return routes;
    }

    private static async Task<Ok<List<DocumentResponse>>> ListDocumentsAsync(
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var documents = await database.Documents
            .AsNoTracking()
            .Where(document => document.SessionId == null || document.SessionId == sessionId)
            .OrderBy(document => document.SessionId != null)
            .ThenBy(document => document.SessionId == null ? document.Name : null)
            .ThenBy(document => document.CreatedAt)
            .Select(DocumentResponse.Projection)
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(documents);
    }

    /// <summary>Reads the form by hand, so that every refusal has a code and a huge body is never buffered.</summary>
    private static async Task<IResult> UploadDocumentAsync(
        HttpRequest request,
        DocumentUploader uploader,
        IOptions<DocumentsOptions> options,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var (file, requestedCollection, formProblem) =
            await UploadForm.ReadFileAsync(request, options.Value, cancellationToken);
        if (file is null) return formProblem!;

        Guid? collectionId = null;
        if (requestedCollection is not null)
        {
            // Something that is not an id names no collection either.
            if (!Guid.TryParse(requestedCollection, out var parsed)) return CollectionProblems.NotFound();

            collectionId = parsed;
        }

        var (document, uploadProblem) =
            await uploader.UploadAsync(file, session.Id, collectionId, cancellationToken);

        return document is null ? uploadProblem! : TypedResults.Accepted((string?)null, document);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteDocumentAsync(
        Guid id,
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var document = await database.Documents
            .AsNoTracking()
            .Where(candidate => candidate.Id == id
                && (candidate.SessionId == null || candidate.SessionId == sessionId))
            .Select(DocumentResponse.Projection)
            .SingleOrDefaultAsync(cancellationToken);

        if (document is null) return DocumentProblems.DocumentNotFound();

        if (document.IsSample) return DocumentProblems.SampleReadOnly();

        await database.Documents
            .Where(candidate => candidate.Id == id && candidate.SessionId == sessionId)
            .ExecuteDeleteAsync(cancellationToken);
        await CitationPreviews.DropDeletedAsync(database, sessionId, cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<PassageResponse>, ProblemHttpResult>> GetPassageAsync(
        Guid documentId,
        Guid chunkId,
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var passage = await database.Chunks
            .AsNoTracking()
            .Where(chunk => chunk.Id == chunkId
                && chunk.DocumentId == documentId
                && (chunk.Document!.SessionId == null || chunk.Document.SessionId == sessionId))
            .Select(chunk => new PassageResponse(
                chunk.Id,
                chunk.DocumentId,
                chunk.Document!.Name,
                chunk.Index,
                chunk.Text))
            .SingleOrDefaultAsync(cancellationToken);

        return passage is null ? DocumentProblems.PassageNotFound() : TypedResults.Ok(passage);
    }
}
