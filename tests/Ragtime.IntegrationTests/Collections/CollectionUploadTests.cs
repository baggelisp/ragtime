using System.Net;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Collections;

public sealed class CollectionUploadTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Creates_the_default_collection_once_for_parallel_first_uploads()
    {
        // The race is narrow, so several visitors make their first uploads.
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?>
            {
                ["RateLimits:UploadsPerHour"] = "100",
                ["RateLimits:UploadsPerDay"] = "100",
            });
        foreach (var _ in Enumerable.Range(1, 6))
        {
            var (visitor, _) = await ChatScenario.CreateVisitorAsync(application);

            var uploaded = await Task.WhenAll(Enumerable.Range(1, 5)
                .Select(number => visitor.UploadDocumentAsync($"{number}.txt", "Text.")));

            var collection = Assert.Single(await visitor.ListCollectionsAsync());
            Assert.Equal(("My documents", 5), (collection.Name, collection.DocumentCount));
            Assert.All(uploaded, document => Assert.Equal(collection.Id, document.CollectionId));
        }
    }

    [Fact]
    public async Task Refuses_a_collection_the_visitor_cannot_upload_to()
    {
        var (owner, _) = await ChatScenario.CreateVisitorAsync(_application);
        var (stranger, _) = await ChatScenario.CreateVisitorAsync(_application);
        var own = await owner.AddCollectionAsync("Private");
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));

        using var others = await stranger.UploadAsync("a.txt", "A.", own.Id.ToString());
        using var unknown = await stranger.UploadAsync("b.txt", "B.", Guid.NewGuid().ToString());
        using var broken = await stranger.UploadAsync("c.txt", "C.", "not-an-id");
        using var sample = await stranger.UploadAsync("d.txt", "D.", Collection.SampleId.ToString());

        await others.AssertProblemAsync(HttpStatusCode.NotFound, "collection_not_found");
        await unknown.AssertProblemAsync(HttpStatusCode.NotFound, "collection_not_found");
        await broken.AssertProblemAsync(HttpStatusCode.NotFound, "collection_not_found");
        await sample.AssertProblemAsync(HttpStatusCode.Forbidden, "sample_read_only");
        Assert.Single(await stranger.ListDocumentsAsync());
        Assert.Single(await stranger.ListCollectionsAsync());
    }
}
