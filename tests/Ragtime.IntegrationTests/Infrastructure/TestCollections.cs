using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>Every stored document belongs to a collection; this gives the one a test does not care about.</summary>
internal static class TestCollections
{
    /// <summary>The sample collection, or the default one of a session. Created when missing.</summary>
    public static async Task<Guid> EnsureAsync(RagtimeDbContext database, Guid? sessionId)
    {
        var name = sessionId is null ? "EU AI Act" : "My documents";
        var existing = await database.Collections.SingleOrDefaultAsync(
            collection => collection.SessionId == sessionId && collection.Name == name);
        if (existing is not null) return existing.Id;

        var created = new Collection
        {
            Id = sessionId is null ? Collection.SampleId : Guid.CreateVersion7(),
            Name = name,
            SessionId = sessionId,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        database.Collections.Add(created);
        await database.SaveChangesAsync();

        return created.Id;
    }
}
