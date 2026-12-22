using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Conversations;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Collections;

/// <summary>Every change to a visitor's collections, each under the lock that uploads take too.</summary>
public sealed class CollectionStore(RagtimeDbContext database, TimeProvider timeProvider)
{
    internal async Task<(CollectionResponse? Collection, ProblemHttpResult? Problem)> CreateAsync(
        string name,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        // Chosen here, so that a retry recognises what an earlier attempt committed.
        var id = Guid.CreateVersion7();
        var problem = await database.WithDocumentLockAsync(
            sessionId,
            token => TryAddAsync(
                new Collection { Id = id, Name = name, SessionId = sessionId, CreatedAt = timeProvider.GetUtcNow() },
                token),
            cancellationToken);

        return problem is null
            ? (new CollectionResponse(id, name, IsSample: false, DocumentCount: 0), null)
            : (null, problem);
    }

    /// <summary>Deletes the collection with its documents. Null when it did.</summary>
    internal async Task<ProblemHttpResult?> DeleteAsync(
        Guid id,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        // Looked at first without the lock, so that an id that cannot be deleted does not wait behind the uploads.
        var refusal = await CheckDeletableAsync(id, sessionId, cancellationToken);
        if (refusal is not null) return refusal;

        var problem = await database.WithDocumentLockAsync(
            sessionId,
            async token =>
            {
                var changed = await CheckDeletableAsync(id, sessionId, token);
                if (changed is not null) return changed;

                await database.Documents.Where(document => document.CollectionId == id).ExecuteDeleteAsync(token);
                await database.Collections.Where(collection => collection.Id == id).ExecuteDeleteAsync(token);

                return null;
            },
            cancellationToken);
        if (problem is null) await CitationPreviews.DropDeletedAsync(database, sessionId, cancellationToken);

        return problem;
    }

    /// <summary>
    /// The collection an upload goes into. Only for work that holds the session's document lock. A missing default
    /// collection is added to the context, to be saved together with the document.
    /// </summary>
    internal async Task<(Guid CollectionId, ProblemHttpResult? Problem)> FindUploadTargetAsync(
        Guid? requestedId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        if (requestedId is { } id)
        {
            var found = await FindVisibleOrNullAsync(id, sessionId, cancellationToken);
            if (found is null) return (id, CollectionProblems.NotFound());

            return (id, found.SessionId is null ? CollectionProblems.SampleReadOnly() : null);
        }

        var existing = await database.Collections
            .AsNoTracking()
            .SingleOrDefaultAsync(
                collection => collection.SessionId == sessionId && collection.Name == CollectionName.Default,
                cancellationToken);
        if (existing is not null) return (existing.Id, null);

        var created = new Collection
        {
            Name = CollectionName.Default,
            SessionId = sessionId,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        database.Collections.Add(created);

        return (created.Id, null);
    }

    /// <summary>Deletes the visitors' collections that are empty and were created before the given time.</summary>
    internal async Task DeleteEmptyAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken)
    {
        var expired = database.Collections.Where(collection => collection.SessionId != null
            && collection.CreatedAt < createdBefore
            && !collection.Documents.Any());
        var sessionIds = await expired
            .Select(collection => collection.SessionId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        // One session at a time and under its lock, so that no upload is just choosing what is deleted here.
        foreach (var sessionId in sessionIds)
        {
            await database.WithDocumentLockAsync(
                sessionId,
                token => expired.Where(collection => collection.SessionId == sessionId).ExecuteDeleteAsync(token),
                cancellationToken);
        }
    }

    /// <summary>Null when the session may delete the collection.</summary>
    private async Task<ProblemHttpResult?> CheckDeletableAsync(
        Guid id,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var found = await FindVisibleOrNullAsync(id, sessionId, cancellationToken);
        if (found is null) return CollectionProblems.NotFound();

        return found.SessionId is null ? CollectionProblems.SampleReadOnly() : null;
    }

    private async Task<ProblemHttpResult?> TryAddAsync(Collection added, CancellationToken cancellationToken)
    {
        var own = database.Collections.Where(collection => collection.SessionId == added.SessionId);

        if (await own.AnyAsync(collection => collection.Id == added.Id, cancellationToken)) return null;

        if (await own.AnyAsync(collection => collection.Name == added.Name, cancellationToken))
        {
            return CollectionProblems.NameTaken();
        }

        // One place is kept for the default collection, so that a plain upload is always possible.
        var others = await own.CountAsync(
            collection => collection.Name != CollectionName.Default,
            cancellationToken);
        if (added.Name != CollectionName.Default && others >= CollectionLimits.MaxPerSession - 1)
        {
            return CollectionProblems.TooMany();
        }

        database.Collections.Add(added);
        await database.SaveChangesAsync(cancellationToken);

        return null;
    }

    private Task<Collection?> FindVisibleOrNullAsync(Guid id, Guid sessionId, CancellationToken cancellationToken) =>
        database.Collections
            .AsNoTracking()
            .SingleOrDefaultAsync(
                collection => collection.Id == id
                    && (collection.SessionId == null || collection.SessionId == sessionId),
                cancellationToken);
}
