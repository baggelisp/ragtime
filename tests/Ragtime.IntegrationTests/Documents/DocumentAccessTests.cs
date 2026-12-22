using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

public sealed class DocumentAccessTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Lists_samples_first_and_then_own_documents_by_age()
    {
        using var visitor = _application.CreateClient();
        using var stranger = _application.CreateClient();
        await visitor.UploadDocumentAsync("older.txt", "Older.");
        _application.Time.Advance(TimeSpan.FromMinutes(1));
        await visitor.UploadDocumentAsync("newer.txt", "Newer.");
        await stranger.UploadDocumentAsync("private.txt", "Private.");
        await AddSampleAsync("sample.txt");

        var documents = await visitor.ListDocumentsAsync();

        Assert.Equal(["sample.txt", "older.txt", "newer.txt"], documents.Select(document => document.Name));
        Assert.Equal([true, false, false], documents.Select(document => document.IsSample));
    }

    [Fact]
    public async Task Deletes_an_own_document_with_its_passages()
    {
        using var visitor = _application.CreateClient();
        var document = await visitor.UploadDocumentAsync("own.txt", "Mine.");
        await visitor.WaitForDocumentAsync("own.txt");

        using var response = await visitor.DeleteDocumentAsync(document.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await visitor.ListDocumentsAsync());
        Assert.False(await _application.QueryDatabaseAsync(database => database.Chunks.AnyAsync()));
    }

    [Fact]
    public async Task Hides_the_documents_of_other_visitors()
    {
        using var owner = _application.CreateClient();
        using var stranger = _application.CreateClient();
        var document = await owner.UploadDocumentAsync("secret.txt", "Secret.");
        await owner.WaitForDocumentAsync("secret.txt");
        var chunkId = await ChunkIdOfAsync(document.Id);

        using var deletion = await stranger.DeleteDocumentAsync(document.Id);
        using var passage = await stranger.GetPassageAsync(document.Id, chunkId);

        await deletion.AssertProblemAsync(HttpStatusCode.NotFound, "document_not_found");
        await passage.AssertProblemAsync(HttpStatusCode.NotFound, "passage_not_found");
        Assert.Single(await owner.ListDocumentsAsync());
    }

    [Fact]
    public async Task Keeps_samples_read_only_but_readable()
    {
        using var visitor = _application.CreateClient();
        var sampleId = await AddSampleAsync("sample.txt");
        var chunkId = await ChunkIdOfAsync(sampleId);

        using var deletion = await visitor.DeleteDocumentAsync(sampleId);
        using var passage = await visitor.GetPassageAsync(sampleId, chunkId);

        await deletion.AssertProblemAsync(HttpStatusCode.Forbidden, "sample_read_only");
        var body = await passage.Content.ReadFromJsonAsync<PassageJson>(TestContext.Current.CancellationToken);
        Assert.Equal(new PassageJson(chunkId, sampleId, "sample.txt", 0, "A sample passage."), body);
    }

    [Fact]
    public async Task Does_not_find_a_passage_under_another_document()
    {
        using var visitor = _application.CreateClient();
        var first = await AddSampleAsync("first.txt");
        var second = await AddSampleAsync("second.txt");

        using var response = await visitor.GetPassageAsync(first, await ChunkIdOfAsync(second));

        await response.AssertProblemAsync(HttpStatusCode.NotFound, "passage_not_found");
    }

    private Task<Guid> ChunkIdOfAsync(Guid documentId) => _application.QueryDatabaseAsync(database => database.Chunks
        .Where(chunk => chunk.DocumentId == documentId)
        .Select(chunk => chunk.Id)
        .SingleAsync());

    private Task<Guid> AddSampleAsync(string name) => _application.QueryDatabaseAsync(async database =>
    {
        var document = new Document
        {
            Name = name,
            CollectionId = await TestCollections.EnsureAsync(database, sessionId: null),
            Status = DocumentStatus.Ready,
            CreatedAt = _application.Time.GetUtcNow(),
        };
        document.Chunks.Add(new Chunk
        {
            DocumentId = document.Id,
            Index = 0,
            Text = "A sample passage.",
            Embedding = new(FakeEmbeddingGenerator.Embed("A sample passage.")),
        });
        database.Documents.Add(document);
        await database.SaveChangesAsync();

        return document.Id;
    });

    private sealed record PassageJson(Guid Id, Guid DocumentId, string DocumentName, int Index, string Text);
}
