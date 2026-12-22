using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

public sealed class SampleAndCleanupTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly DirectoryInfo _samples = Directory.CreateTempSubdirectory("ragtime-samples-");

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync()
    {
        _samples.Delete(recursive: true);

        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Seeds_the_samples_and_keeps_them_current()
    {
        await WriteSampleAsync("kept.md", "Cats purr.");
        await WriteSampleAsync("removed.txt", "Dogs bark.");
        await WriteSampleAsync("ignored.json", "{}");
        await using var application = CreateApplication();
        using var visitor = application.CreateClient();
        var kept = await visitor.WaitForDocumentAsync("kept.md");
        await visitor.WaitForDocumentAsync("removed.txt");
        Assert.True(kept.IsSample);
        Assert.Equal(2, (await visitor.ListDocumentsAsync()).Length);

        File.Delete(Path.Combine(_samples.FullName, "removed.txt"));
        await using var restarted = await application.RestartAsync(
            sqlServer,
            ("Documents:SamplesPath", _samples.FullName),
            ("Ai:EmbeddingModel", "another-model"));
        using var secondVisitor = restarted.CreateClient();

        await DocumentApi.EventuallyAsync(async () => await application.QueryDatabaseAsync(database =>
            database.Documents.AnyAsync(document => document.EmbeddingModel == "another-model")));
        var remaining = Assert.Single(await secondVisitor.ListDocumentsAsync());
        Assert.Equal(kept.Id, remaining.Id);
        Assert.Equal("ready", remaining.Status);
        Assert.Equal(1, await application.QueryDatabaseAsync(database => database.Chunks.CountAsync()));
    }

    [Fact]
    public async Task Tries_a_failed_sample_again_at_the_next_start()
    {
        await WriteSampleAsync("sample.txt", "Cats purr.");
        await using var application = CreateApplication();
        using var visitor = application.CreateClient();
        await visitor.WaitForDocumentAsync("sample.txt");
        // Failed with the current model, as after a change of model and back again.
        await application.QueryDatabaseAsync(database => database.Documents.ExecuteUpdateAsync(setters => setters
            .SetProperty(document => document.Status, DocumentStatus.Failed)
            .SetProperty(document => document.FailureCode, "ingestion_failed")
            .SetProperty(document => document.IngestionAttempts, 3)));

        await using var restarted = await application.RestartAsync(
            sqlServer,
            ("Documents:SamplesPath", _samples.FullName));
        using var secondVisitor = restarted.CreateClient();

        await secondVisitor.WaitForDocumentAsync("sample.txt");
    }

    [Fact]
    public async Task Starts_without_a_samples_folder()
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["Documents:SamplesPath"] = "no-such-folder" });
        using var visitor = application.CreateClient();

        await visitor.UploadDocumentAsync("own.txt", "Mine.");
        await visitor.WaitForDocumentAsync("own.txt");
    }

    [Fact]
    public async Task Removes_uploads_older_than_a_day_but_no_samples()
    {
        await WriteSampleAsync("sample.txt", "Cats purr.");
        await using var application = CreateApplication();
        using var visitor = application.CreateClient();
        await visitor.UploadDocumentAsync("own.txt", "Mine.");
        await visitor.WaitForDocumentAsync("own.txt");
        await visitor.WaitForDocumentAsync("sample.txt");

        application.Time.Advance(TimeSpan.FromHours(25));

        await DocumentApi.EventuallyAsync(async () => (await visitor.ListDocumentsAsync()).Length == 1);
        Assert.True(Assert.Single(await visitor.ListDocumentsAsync()).IsSample);
    }

    private RagtimeApplication CreateApplication() => new(
        sqlServer,
        new Dictionary<string, string?> { ["Documents:SamplesPath"] = _samples.FullName });

    private Task WriteSampleAsync(string name, string text) =>
        File.WriteAllTextAsync(Path.Combine(_samples.FullName, name), text, TestContext.Current.CancellationToken);
}
