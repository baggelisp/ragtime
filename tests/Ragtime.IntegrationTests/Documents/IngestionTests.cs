using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Ragtime.Api.Ai;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;
using Ragtime.UnitTests.Documents;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Ragtime.IntegrationTests.Documents;

public sealed class IngestionTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Text = "Cats purr.\n\nDogs bark.";

    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Stores_embedded_chunks_and_drops_the_upload()
    {
        using var visitor = _application.CreateClient();

        var uploaded = await visitor.UploadDocumentAsync("pets.md", Text);
        await visitor.WaitForDocumentAsync("pets.md");

        var document = await _application.QueryDatabaseAsync(database => database.Documents
            .Include(entity => entity.Chunks)
            .Include(entity => entity.Content)
            .SingleAsync(entity => entity.Id == uploaded.Id));
        Assert.Equal("nomic-embed-text", document.EmbeddingModel);
        Assert.Null(document.Content);
        var chunk = Assert.Single(document.Chunks);
        Assert.Equal(Text, chunk.Text);
        Assert.Equal(FakeEmbeddingGenerator.Embed($"pets.md\n\n{Text}"), chunk.Embedding.Memory.ToArray());
    }

    [Fact]
    public async Task Ingests_a_pdf()
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        builder.AddPage(UglyToad.PdfPig.Content.PageSize.A4)
            .AddText("Parrots talk.", 12, new PdfPoint(25, 700), font);
        using var visitor = _application.CreateClient();

        using var response = await visitor.UploadAsync("birds.pdf", builder.Build());
        var document = await visitor.WaitForDocumentAsync("birds.pdf");

        var text = await _application.QueryDatabaseAsync(database => database.Chunks
            .Where(chunk => chunk.DocumentId == document.Id)
            .Select(chunk => chunk.Text)
            .SingleAsync());
        Assert.Equal("Parrots talk.", text);
    }

    [Theory]
    [InlineData("blank.txt", "  \n  ", "no_text_found")]
    [InlineData("broken.pdf", "%PDF-1.7 nothing else", "file_unreadable")]
    public async Task Marks_a_bad_file_as_failed(string name, string content, string failureCode)
    {
        using var visitor = _application.CreateClient();

        await visitor.UploadDocumentAsync(name, content);
        var document = await visitor.WaitForDocumentAsync(name, "failed");

        Assert.Equal(failureCode, document.FailureCode);
        Assert.False(await _application.QueryDatabaseAsync(database => database.DocumentContents.AnyAsync()));
    }

    [Fact]
    public async Task Survives_a_pdf_bomb_and_goes_on()
    {
        using var visitor = _application.CreateClient();

        using var response = await visitor.UploadAsync("bomb.pdf", PdfBomb.Create());
        var bomb = await visitor.WaitForDocumentAsync("bomb.pdf", "failed");
        await visitor.UploadDocumentAsync("next.txt", Text);
        await visitor.WaitForDocumentAsync("next.txt");

        Assert.Equal("document_too_long", bomb.FailureCode);
    }

    [Fact]
    public async Task Goes_on_after_a_document_that_failed()
    {
        using var visitor = _application.CreateClient();
        _application.EmbeddingGenerator.Failure = new HttpRequestException("The model server is gone.");
        await visitor.UploadDocumentAsync("first.txt", Text);
        var first = await visitor.WaitForDocumentAsync("first.txt", "failed");

        _application.EmbeddingGenerator.Failure = null;
        await visitor.UploadDocumentAsync("second.txt", Text);
        await visitor.WaitForDocumentAsync("second.txt");

        Assert.Equal("ingestion_failed", first.FailureCode);
    }

    [Fact]
    public async Task Waits_for_the_models_to_be_ready()
    {
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.Remove(services.Last(service => service.ServiceType == typeof(IHostedService)
                && service.ImplementationType?.Name == "HostedModelReadiness"))));
        using var visitor = application.CreateClient();
        await visitor.UploadDocumentAsync("pets.txt", Text);
        await Task.Delay(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.Equal("processing", Assert.Single(await visitor.ListDocumentsAsync()).Status);

        application.Services.GetRequiredService<AiReadiness>().MarkReady();

        await visitor.WaitForDocumentAsync("pets.txt");
    }

    [Fact]
    public async Task Embeds_in_batches_of_sixteen()
    {
        var generator = new RecordingEmbeddingGenerator();
        generator.Gate.SetResult();
        await using var application = WithGenerator(generator, ("Documents:ChunkTokens", "20"),
            ("Documents:OverlapTokens", "0"));
        using var visitor = application.CreateClient();
        var text = string.Join("\n\n", Enumerable.Range(1, 40)
            .Select(number => $"Paragraph number {number} has a few words of its own to fill one chunk."));

        await visitor.UploadDocumentAsync("long.txt", text);
        var document = await visitor.WaitForDocumentAsync("long.txt");

        Assert.Equal([16, 16, 8], generator.BatchSizes);
        var indexes = await _application.QueryDatabaseAsync(database => database.Chunks
            .Where(chunk => chunk.DocumentId == document.Id)
            .OrderBy(chunk => chunk.Index)
            .Select(chunk => chunk.Index)
            .ToListAsync());
        Assert.Equal(Enumerable.Range(0, 40), indexes);
    }

    [Fact]
    public async Task Forgets_a_document_deleted_while_it_was_being_ingested()
    {
        var generator = new RecordingEmbeddingGenerator();
        await using var application = WithGenerator(generator);
        using var visitor = application.CreateClient();
        var doomed = await visitor.UploadDocumentAsync("doomed.txt", Text);
        await generator.Started.Task.WaitAsync(TestContext.Current.CancellationToken);

        using var deleted = await visitor.DeleteDocumentAsync(doomed.Id);
        generator.Gate.SetResult();
        await visitor.UploadDocumentAsync("next.txt", Text);
        var next = await visitor.WaitForDocumentAsync("next.txt");

        Assert.Equal(next.Id, Assert.Single(await visitor.ListDocumentsAsync()).Id);
        Assert.Equal(1, await _application.QueryDatabaseAsync(database => database.Chunks.CountAsync()));
    }

    [Fact]
    public async Task Resumes_processing_documents_after_a_restart()
    {
        using var firstVisitor = _application.CreateClient();
        var id = Guid.CreateVersion7();
        await _application.QueryDatabaseAsync(async database =>
        {
            var sessionId = Guid.NewGuid();
            database.Documents.Add(new Document
            {
                CollectionId = await TestCollections.EnsureAsync(database, sessionId),
                Id = id,
                Name = "interrupted.txt",
                SessionId = sessionId,
                CreatedAt = _application.Time.GetUtcNow(),
                Content = new DocumentContent { DocumentId = id, Bytes = "Cats purr."u8.ToArray() },
            });

            return await database.SaveChangesAsync();
        });

        await using var restarted = await _application.RestartAsync(sqlServer);
        using var secondVisitor = restarted.CreateClient();

        await DocumentApi.EventuallyAsync(() => _application.QueryDatabaseAsync(database =>
            database.Documents.AnyAsync(document => document.Id == id && document.Status == DocumentStatus.Ready)));
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> WithGenerator(
        RecordingEmbeddingGenerator generator,
        params (string Key, string Value)[] settings) =>
        _application.WithWebHostBuilder(builder =>
        {
            foreach (var (key, value) in settings) builder.UseSetting(key, value);

            builder.ConfigureTestServices(services =>
                services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(generator));
        });
}
