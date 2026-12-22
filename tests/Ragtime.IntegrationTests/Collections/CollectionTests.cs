using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Data.Entities;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Collections;

public sealed class CollectionTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Default = "My documents";
    private readonly RagtimeApplication _application = new(sqlServer);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Lists_the_sample_collection_first_with_document_counts()
    {
        var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);
        var own = await visitor.AddCollectionAsync("  Reports  ");
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        await visitor.UploadDocumentAsync("one.txt", "One.", own.Id);

        var list = await visitor.ListCollectionsAsync();

        Assert.Equal(
            [("EU AI Act", true, 1), ("Reports", false, 1)],
            list.Select(collection => (collection.Name, collection.IsSample, collection.DocumentCount)));
        Assert.Equal(own.Id, list[1].Id);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"name\":\"   \"}")]
    [InlineData("{\"name\":\"a\\u0007b\"}")]
    [InlineData("{\"name\":5}")]
    [InlineData("not json")]
    public async Task Refuses_an_invalid_name(string body)
    {
        using var visitor = _application.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        using var response = await visitor.PostAsync("/api/collections", content, Cancellation);

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "collection_name_invalid");
    }

    [Fact]
    public async Task Accepts_60_characters_and_refuses_61()
    {
        using var visitor = _application.CreateClient();

        await visitor.AddCollectionAsync(new string('a', 60));
        using var response = await visitor.CreateCollectionAsync(new string('b', 61));

        await response.AssertProblemAsync(HttpStatusCode.BadRequest, "collection_name_invalid");
    }

    [Fact]
    public async Task Keeps_names_unique_per_visitor_whatever_their_case()
    {
        using var visitor = _application.CreateClient();
        using var neighbour = _application.CreateClient();
        await visitor.AddCollectionAsync("Άρθρα");

        using var again = await visitor.CreateCollectionAsync(" άρθρα ");
        await neighbour.AddCollectionAsync("Άρθρα");

        await again.AssertProblemAsync(HttpStatusCode.Conflict, "collection_name_taken");
    }

    [Fact]
    public async Task Refuses_a_duplicate_name_in_the_database_too()
    {
        using var visitor = _application.CreateClient();
        var sessionId = Guid.NewGuid();

        await Assert.ThrowsAsync<DbUpdateException>(() => _application.QueryDatabaseAsync(database =>
        {
            database.Collections.AddRange(new[] { "Notes", "NOTES" }.Select(name => new Collection
            {
                Name = name,
                SessionId = sessionId,
                CreatedAt = _application.Time.GetUtcNow(),
            }));

            return database.SaveChangesAsync(Cancellation);
        }));
    }

    [Fact]
    public async Task Creates_one_collection_when_the_same_name_arrives_at_once()
    {
        var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => visitor.CreateCollectionAsync("Twice")));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(4, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        Assert.Single(await visitor.ListCollectionsAsync());
    }

    [Fact]
    public async Task Keeps_the_limit_when_many_collections_arrive_at_once()
    {
        foreach (var _ in Enumerable.Range(1, 3))
        {
            var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);

            var responses = await Task.WhenAll(
                Enumerable.Range(1, 6).Select(number => visitor.CreateCollectionAsync($"Collection {number}")));

            Assert.Equal(4, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.Equal(4, (await visitor.ListCollectionsAsync()).Length);
        }
    }

    [Fact]
    public async Task Keeps_room_for_the_default_collection_within_the_limit_of_five()
    {
        var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);
        foreach (var number in Enumerable.Range(1, 4)) await visitor.AddCollectionAsync($"Collection {number}");

        using var fifth = await visitor.CreateCollectionAsync("One too many");
        await visitor.UploadDocumentAsync("plain.txt", "Plain upload.");

        await fifth.AssertProblemAsync(HttpStatusCode.Conflict, "too_many_collections");
        var list = await visitor.ListCollectionsAsync();
        Assert.Equal(5, list.Length);
        Assert.Contains(list, collection => collection.Name == Default);
    }

    [Fact]
    public async Task Treats_the_default_name_in_any_case_as_the_default_collection()
    {
        var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);
        foreach (var number in Enumerable.Range(1, 4)) await visitor.AddCollectionAsync($"Collection {number}");

        var created = await visitor.AddCollectionAsync("my DOCUMENTS");
        var uploaded = await visitor.UploadDocumentAsync("plain.txt", "Plain upload.");

        Assert.Equal(Default, created.Name);
        Assert.Equal(created.Id, uploaded.CollectionId);
    }

    [Fact]
    public async Task Deletes_a_collection_with_its_documents()
    {
        var (visitor, _) = await ChatScenario.CreateVisitorAsync(_application);
        var own = await visitor.AddCollectionAsync("Old");
        await visitor.UploadDocumentAsync("one.txt", "One.", own.Id);
        await visitor.UploadDocumentAsync("kept.txt", "Kept.");
        await visitor.WaitForDocumentAsync("one.txt");

        using var response = await visitor.DeleteCollectionAsync(own.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("kept.txt", Assert.Single(await visitor.ListDocumentsAsync()).Name);
        Assert.Equal(Default, Assert.Single(await visitor.ListCollectionsAsync()).Name);
        Assert.Equal(0, await _application.QueryDatabaseAsync(database =>
            database.Chunks.CountAsync(chunk => chunk.Text == "One.", Cancellation)));
    }

    [Fact]
    public async Task Protects_the_sample_collection_and_other_visitors_collections()
    {
        var (owner, _) = await ChatScenario.CreateVisitorAsync(_application);
        var (stranger, _) = await ChatScenario.CreateVisitorAsync(_application);
        var own = await owner.AddCollectionAsync("Private");
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));

        using var others = await stranger.DeleteCollectionAsync(own.Id);
        using var unknown = await stranger.DeleteCollectionAsync(Guid.NewGuid());
        using var sample = await stranger.DeleteCollectionAsync(Collection.SampleId);

        await others.AssertProblemAsync(HttpStatusCode.NotFound, "collection_not_found");
        await unknown.AssertProblemAsync(HttpStatusCode.NotFound, "collection_not_found");
        await sample.AssertProblemAsync(HttpStatusCode.Forbidden, "sample_read_only");
        Assert.Contains(await owner.ListCollectionsAsync(), collection => collection.Id == own.Id);
    }

    [Fact]
    public async Task Counts_new_collections_against_a_limit_of_their_own()
    {
        await using var application = new RagtimeApplication(sqlServer, new Dictionary<string, string?>
        {
            ["RateLimits:CollectionsPerHour"] = "2",
            ["RateLimits:UploadsPerHour"] = "1",
        });
        using var visitor = application.CreateClient();
        await visitor.AddCollectionAsync("First");
        await visitor.AddCollectionAsync("Second");

        using var third = await visitor.CreateCollectionAsync("Third");
        using var upload = await visitor.UploadAsync("own.txt", "Mine.");

        await third.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.Equal(HttpStatusCode.Accepted, upload.StatusCode);
    }

    // Unknown ids must not queue behind the visitor's uploads.
    [Fact]
    public async Task Answers_an_unknown_id_without_waiting_for_the_session_lock()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await _application.QueryDatabaseAsync(async database =>
        {
            await using var transaction = await database.Database.BeginTransactionAsync();
            var resource = $"documents:{sessionId:N}";
            await database.Database.ExecuteSqlAsync(
                $"EXEC sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive'");
            var patience = TimeSpan.FromSeconds(5);

            using var response = await visitor.DeleteCollectionAsync(Guid.NewGuid()).WaitAsync(patience);

            await response.AssertProblemAsync(HttpStatusCode.NotFound, "collection_not_found");

            return true;
        });
    }

    [Fact]
    public async Task Removes_empty_collections_past_the_retention_only()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var now = _application.Time.GetUtcNow();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        await StoreCollectionAsync(sessionId, "Old and empty", now.AddHours(-23.9));
        var used = await StoreCollectionAsync(sessionId, "Old but used", now.AddHours(-23.9));
        await StoreCollectionAsync(sessionId, "New and empty", now.AddHours(-1));
        await visitor.UploadDocumentAsync("fresh.txt", "Fresh.", used);

        _application.Time.Advance(TimeSpan.FromMinutes(15));

        await DocumentApi.EventuallyAsync(async () => (await visitor.ListCollectionsAsync()).Length == 3);
        Assert.Equal(
            ["EU AI Act", "Old but used", "New and empty"],
            (await visitor.ListCollectionsAsync()).Select(collection => collection.Name));
    }

    private Task<Guid> StoreCollectionAsync(Guid sessionId, string name, DateTimeOffset createdAt) =>
        _application.QueryDatabaseAsync(async database =>
        {
            var collection = new Collection { Name = name, SessionId = sessionId, CreatedAt = createdAt };
            database.Collections.Add(collection);
            await database.SaveChangesAsync(Cancellation);

            return collection.Id;
        });
}
