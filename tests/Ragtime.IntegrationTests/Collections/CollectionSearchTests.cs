using System.Net;
using Microsoft.Extensions.AI;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Collections;

public sealed class CollectionSearchTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Question = "Where is the law?";
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData(false, false, new[] { "first.pdf", "sample.pdf", "second.pdf" })]
    [InlineData(true, false, new[] { "second.pdf" })]
    [InlineData(true, true, new[] { "sample.pdf", "second.pdf" })]
    public async Task Searches_the_chosen_collections(bool isFiltered, bool addsSample, string[] expected)
    {
        var (visitor, second) = await ArrangeAsync();
        Guid[]? chosen = isFiltered ? [second, .. addsSample ? [Collection.SampleId] : Array.Empty<Guid>()] : null;

        using var response = await ChatScenario.AskAsync(visitor, Question, collectionIds: chosen);
        await ChatScenario.ReadEventsAsync(response);

        var prompt = Assert.Single(_application.ChatClient.Requests).Single(message => message.Role == ChatRole.User);
        string[] all = ["first.pdf", "sample.pdf", "second.pdf"];
        Assert.Equal(expected, all.Where(prompt.Text.Contains));
    }

    [Fact]
    public async Task Ignores_collections_the_visitor_cannot_see()
    {
        var (_, othersCollection) = await ArrangeAsync();
        var (stranger, _) = await ChatScenario.CreateVisitorAsync(_application);

        using var alone = await ChatScenario.AskAsync(stranger, Question, collectionIds: [othersCollection]);
        using var none = await ChatScenario.AskAsync(stranger, Question, collectionIds: []);
        using var withSample = await ChatScenario.AskAsync(
            stranger,
            Question,
            collectionIds: [othersCollection, Collection.SampleId]);
        await ChatScenario.ReadEventsAsync(withSample);

        await alone.AssertProblemAsync(HttpStatusCode.Conflict, "no_documents");
        await none.AssertProblemAsync(HttpStatusCode.Conflict, "no_documents");
        var prompt = Assert.Single(_application.ChatClient.Requests)[^1].Text;
        Assert.Contains("sample.pdf", prompt);
        Assert.DoesNotContain("second.pdf", prompt);
    }

    [Fact]
    public async Task Refuses_more_than_20_collection_ids()
    {
        using var visitor = _application.CreateClient();

        using var response = await ChatScenario.AskAsync(
            visitor,
            Question,
            collectionIds: [.. Enumerable.Range(0, 21).Select(_ => Guid.NewGuid())]);

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "too_many_collections");
    }

    private async Task<(HttpClient Visitor, Guid SecondCollection)> ArrangeAsync()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var second = (await visitor.AddCollectionAsync("Second")).Id;
        StoredDocument[] documents =
        [
            new("sample.pdf", null, Question),
            new("first.pdf", sessionId, Question),
            new("second.pdf", sessionId, Question) { CollectionId = second },
        ];
        foreach (var document in documents) await ChatScenario.StoreDocumentAsync(_application, document);

        return (visitor, second);
    }
}
