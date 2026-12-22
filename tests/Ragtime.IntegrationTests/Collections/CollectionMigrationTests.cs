using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Collections;

public sealed class CollectionMigrationTests(SqlServerFixture sqlServer)
{
    private const string PreviousMigration = "AddConversations";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Moves_existing_documents_into_collections()
    {
        var options = new DbContextOptionsBuilder<RagtimeDbContext>()
            .UseSqlServer(sqlServer.CreateConnectionString($"ragtime_{Guid.NewGuid():N}"))
            .Options;
        await using var database = new RagtimeDbContext(options);
        try
        {
            var migrator = database.GetService<IMigrator>();
            await migrator.MigrateAsync(PreviousMigration, Cancellation);
            var firstSession = Guid.NewGuid();
            var secondSession = Guid.NewGuid();
            Guid?[] sessions = [null, null, firstSession, firstSession, secondSession];
            foreach (var session in sessions) await InsertDocumentAsync(database, session);

            await migrator.MigrateAsync(targetMigration: null, Cancellation);

            var collections = await database.Collections
                .AsNoTracking()
                .Include(collection => collection.Documents)
                .ToListAsync(Cancellation);
            Assert.Equal(3, collections.Count);
            var samples = Assert.Single(collections, collection => collection.SessionId is null);
            Assert.Equal((Collection.SampleId, "EU AI Act", 2), (samples.Id, samples.Name, samples.Documents.Count));
            Assert.All(samples.Documents, document => Assert.Null(document.SessionId));
            foreach (var (session, count) in new[] { (firstSession, 2), (secondSession, 1) })
            {
                var own = Assert.Single(collections, collection => collection.SessionId == session);
                Assert.Equal(("My documents", count), (own.Name, own.Documents.Count));
                Assert.All(own.Documents, document => Assert.Equal(session, document.SessionId));
            }
        }
        finally
        {
            await database.Database.EnsureDeletedAsync(CancellationToken.None);
        }
    }

    private static Task<int> InsertDocumentAsync(RagtimeDbContext database, Guid? sessionId) =>
        database.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO Documents (Id, Name, Status, CreatedAt, SessionId, IngestionAttempts)
            VALUES (NEWID(), 'file.txt', 'Ready', SYSDATETIMEOFFSET(), {sessionId}, 0)
            """,
            Cancellation);
}
