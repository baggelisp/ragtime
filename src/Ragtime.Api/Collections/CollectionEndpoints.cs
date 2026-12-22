using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data;
using Ragtime.Api.Http;
using Ragtime.Api.Sessions;

namespace Ragtime.Api.Collections;

public static class CollectionEndpoints
{
    private const int MaxBodyBytes = 4 * 1024;

    public static IEndpointRouteBuilder MapCollectionEndpoints(this IEndpointRouteBuilder routes)
    {
        var collections = routes.MapGroup("/api/collections").WithTags("Collections");

        collections.MapGet("/", ListCollectionsAsync);
        // Creating a collection stores something for the visitor, so it shares the budget of uploads.
        collections.MapPost("/", CreateCollectionAsync)
            .RequireRateLimiting(RateLimitPolicies.Uploads)
            .Accepts<CreateCollectionRequest>("application/json")
            .Produces<CollectionResponse>(StatusCodes.Status201Created);
        collections.MapDelete("/{id:guid}", DeleteCollectionAsync);

        return routes;
    }

    private static async Task<Ok<List<CollectionResponse>>> ListCollectionsAsync(
        RagtimeDbContext database,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var sessionId = session.Id;
        var collections = await database.Collections
            .AsNoTracking()
            .Where(collection => collection.SessionId == null || collection.SessionId == sessionId)
            .OrderBy(collection => collection.SessionId != null)
            .ThenBy(collection => collection.CreatedAt)
            .Select(collection => new CollectionResponse(
                collection.Id,
                collection.Name,
                collection.SessionId == null,
                collection.Documents.Count))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(collections);
    }

    private static async Task<IResult> CreateCollectionAsync(
        HttpRequest request,
        CollectionStore collections,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        if (!request.HasJsonContentType())
        {
            return TypedResults.Problem(statusCode: StatusCodes.Status415UnsupportedMediaType);
        }

        var name = CollectionName.DecideNameOrNull(await ReadNameOrNullAsync(request, cancellationToken));
        if (name is null) return CollectionProblems.NameInvalid();

        var (collection, problem) = await collections.CreateAsync(name, session.Id, cancellationToken);

        return collection is null ? problem! : TypedResults.Created((string?)null, collection);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteCollectionAsync(
        Guid id,
        CollectionStore collections,
        IVisitorSession session,
        CancellationToken cancellationToken)
    {
        var problem = await collections.DeleteAsync(id, session.Id, cancellationToken);

        return problem is null ? TypedResults.NoContent() : problem;
    }

    /// <summary>Reads the body by hand, so that it is bounded and broken JSON has a code.</summary>
    private static async Task<string?> ReadNameOrNullAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        // One byte more than allowed shows that there is too much, with or without a Content-Length.
        var buffer = new byte[MaxBodyBytes + 1];
        var length = await request.Body.ReadAtLeastAsync(buffer, buffer.Length, false, cancellationToken);
        if (length > MaxBodyBytes) return null;

        try
        {
            var body = buffer.AsSpan(0, length);

            return JsonSerializer.Deserialize<CreateCollectionRequest>(body, JsonSerializerOptions.Web)?.Name;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
