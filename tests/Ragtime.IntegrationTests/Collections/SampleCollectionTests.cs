using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Collections;

public sealed class SampleCollectionTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly DirectoryInfo _samples = Directory.CreateTempSubdirectory("ragtime-samples-");

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync()
    {
        _samples.Delete(recursive: true);

        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Seeds_the_samples_into_their_collection_and_removes_it_with_them()
    {
        var file = Path.Combine(_samples.FullName, "act.md");
        await File.WriteAllTextAsync(file, "The act.", TestContext.Current.CancellationToken);
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["Documents:SamplesPath"] = _samples.FullName });
        using var visitor = application.CreateClient();

        var sample = await visitor.WaitForDocumentAsync("act.md");
        var collection = Assert.Single(await visitor.ListCollectionsAsync());
        Assert.Equal(new CollectionJson(Collection.SampleId, "EU AI Act", true, 1), collection);
        Assert.Equal(Collection.SampleId, sample.CollectionId);

        File.Delete(file);
        await using var restarted = await application.RestartAsync(
            sqlServer,
            ("Documents:SamplesPath", _samples.FullName));
        using var secondVisitor = restarted.CreateClient();

        await DocumentApi.EventuallyAsync(async () => (await secondVisitor.ListCollectionsAsync()).Length == 0);
    }
}
