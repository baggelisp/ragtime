using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.Api.Data;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

public sealed class IngestionRecoveryTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private static readonly TimeSpan RequeueInterval = TimeSpan.FromMinutes(1);

    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Picks_up_a_processing_document_that_was_never_queued()
    {
        using var visitor = _application.CreateClient();
        var id = await StoreUnqueuedAsync(attempts: 0);

        _application.Time.Advance(RequeueInterval);

        await DocumentApi.EventuallyAsync(async () => (await FindAsync(id)).Status == DocumentStatus.Ready);
        Assert.Equal(1, (await FindAsync(id)).IngestionAttempts);
    }

    [Fact]
    public async Task Gives_up_on_a_document_after_three_attempts()
    {
        using var visitor = _application.CreateClient();
        var id = await StoreUnqueuedAsync(attempts: 3);

        _application.Time.Advance(RequeueInterval);

        await DocumentApi.EventuallyAsync(async () => (await FindAsync(id)).Status != DocumentStatus.Processing);
        var document = await FindAsync(id);
        Assert.Equal(DocumentStatus.Failed, document.Status);
        Assert.Equal("ingestion_failed", document.FailureCode);
        Assert.False(await _application.QueryDatabaseAsync(database => database.Chunks.AnyAsync()));
    }

    [Fact]
    public async Task Counts_the_attempt_before_the_work_and_does_not_start_it_twice()
    {
        var generator = new RecordingEmbeddingGenerator();
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(generator)));
        using var visitor = application.CreateClient();
        var uploaded = await visitor.UploadDocumentAsync("slow.txt", "Cats purr.");
        await generator.Started.Task.WaitAsync(TestContext.Current.CancellationToken);
        // Queried through this host only: starting the other one would add a second worker.
        Assert.Equal(1, (await FindAsync(application.Services, uploaded.Id)).IngestionAttempts);

        _application.Time.Advance(RequeueInterval);
        generator.Gate.SetResult();
        await visitor.WaitForDocumentAsync("slow.txt");

        Assert.Single(generator.BatchSizes);
        Assert.Equal(1, (await FindAsync(application.Services, uploaded.Id)).IngestionAttempts);
    }

    private Task<Document> FindAsync(Guid id) => FindAsync(_application.Services, id);

    private static async Task<Document> FindAsync(IServiceProvider services, Guid id)
    {
        await using var scope = services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<RagtimeDbContext>().Documents
            .AsNoTracking()
            .SingleAsync(document => document.Id == id);
    }

    private Task<Guid> StoreUnqueuedAsync(int attempts) => _application.QueryDatabaseAsync(async database =>
    {
        var id = Guid.CreateVersion7();
        var sessionId = Guid.NewGuid();
        database.Documents.Add(new Document
        {
            CollectionId = await TestCollections.EnsureAsync(database, sessionId),
            Id = id,
            Name = "stored.txt",
            SessionId = sessionId,
            CreatedAt = _application.Time.GetUtcNow(),
            IngestionAttempts = attempts,
            Content = new DocumentContent { DocumentId = id, Bytes = "Cats purr."u8.ToArray() },
        });
        await database.SaveChangesAsync();

        return id;
    });
}
