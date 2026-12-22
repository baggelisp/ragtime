using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Collections;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Conversations;

/// <summary>What was deleted must not live on in the citations of old answers.</summary>
public sealed class DeletedDocumentTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Secret = "The password is swordfish.";
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Drops_the_preview_when_the_document_is_deleted()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var deleted = await StoreAsync(sessionId, "secret.txt", Secret);
        await StoreAsync(sessionId, "kept.txt", "The password policy applies.");
        var id = await AskAsync(visitor);

        using var response = await visitor.DeleteDocumentAsync(deleted);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain("swordfish", await ReadStoredCitationsAsync());
        var previews = await ReadPreviewsAsync(visitor, id);
        Assert.Equal(string.Empty, previews["secret.txt"]);
        Assert.Equal("The password policy applies.", previews["kept.txt"]);
    }

    [Fact]
    public async Task Drops_the_preview_when_the_collection_is_deleted()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var collection = await visitor.AddCollectionAsync("Private");
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("secret.txt", sessionId, Secret) { CollectionId = collection.Id });
        await AskAsync(visitor);

        using var response = await visitor.DeleteCollectionAsync(collection.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain("swordfish", await ReadStoredCitationsAsync());
    }

    [Fact]
    public async Task Drops_the_preview_when_the_document_expires()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await StoreAsync(sessionId, "secret.txt", Secret);
        // The document is stored with the real clock; the conversation starts much later.
        _application.Time.Advance(TimeSpan.FromHours(20));
        await AskAsync(visitor);

        _application.Time.Advance(TimeSpan.FromHours(5));

        await DocumentApi.EventuallyAsync(async () => !(await ReadStoredCitationsAsync()).Contains("swordfish"));
        Assert.Contains("secret.txt", await ReadStoredCitationsAsync());
    }

    // An answer can be stored just after one of its documents was deleted.
    [Fact]
    public async Task Shows_no_preview_of_a_document_that_is_gone()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var documentId = await StoreAsync(sessionId, "secret.txt", Secret);
        var id = await AskAsync(visitor);
        await _application.QueryDatabaseAsync(database =>
            database.Documents.Where(document => document.Id == documentId).ExecuteDeleteAsync());

        var previews = await ReadPreviewsAsync(visitor, id);

        Assert.Equal(string.Empty, previews["secret.txt"]);
    }

    private Task<Guid> StoreAsync(Guid sessionId, string name, string text) =>
        ChatScenario.StoreDocumentAsync(_application, new StoredDocument(name, sessionId, text));

    private async Task<Guid> AskAsync(HttpClient visitor)
    {
        _application.ChatClient.Answer = "See [1][2].";
        var id = await ConversationScenario.ExchangeAsync(visitor, "What is the password?");
        Assert.Contains("swordfish", await ReadStoredCitationsAsync());

        return id!.Value;
    }

    private async Task<string> ReadStoredCitationsAsync() => string.Concat(await _application.QueryDatabaseAsync(
        database => database.Messages.Select(message => message.Citations).ToListAsync()));

    private static async Task<Dictionary<string, string>> ReadPreviewsAsync(HttpClient visitor, Guid conversationId)
    {
        var conversation = await ConversationScenario.GetAsync(visitor, $"/api/conversations/{conversationId}");

        return conversation.GetProperty("exchanges")[0].GetProperty("citations").EnumerateArray().ToDictionary(
            citation => citation.GetProperty("documentName").GetString()!,
            citation => citation.GetProperty("preview").GetString()!);
    }
}
