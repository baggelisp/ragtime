using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Conversations;

public sealed class ConversationLimitTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const int MaxExchanges = 20;
    private const int MaxConversations = 50;
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Refuses_a_question_in_a_full_conversation()
    {
        var (visitor, sessionId) = await CreateVisitorWithDocumentAsync(_application.CreateClient);
        var id = await ConversationScenario.StoreAsync(
            _application,
            new StoredConversation(sessionId, MaxExchanges));

        using var response = await ChatScenario.AskAsync(visitor, "One more?", id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("conversation_full", await ChatScenario.ReadProblemCodeAsync(response));
        Assert.Empty(_application.ChatClient.Requests);
    }

    [Fact]
    public async Task Drops_the_oldest_conversation_to_make_room()
    {
        var (visitor, sessionId) = await CreateVisitorWithDocumentAsync(_application.CreateClient);
        var oldest = await FillSessionAsync(sessionId);

        var newest = await ConversationScenario.ExchangeAsync(visitor, "Room for me?");

        var ids = await ReadIdsAsync(sessionId);
        Assert.Equal(MaxConversations, ids.Count);
        Assert.Contains(newest!.Value, ids);
        Assert.DoesNotContain(oldest, ids);
    }

    [Theory]
    [InlineData(1, new[] { 0, 1, 2 }, 2)]
    [InlineData(MaxExchanges - 1, null, 1)]
    public async Task Keeps_order_and_limit_when_two_tabs_ask_at_once(
        int existing,
        int[]? expectedIndexes,
        int expectedStored)
    {
        using var model = new GatedChatClient(2);
        await using var gated = CreateGated(model);
        var (visitor, sessionId) = await CreateVisitorWithDocumentAsync(gated.CreateClient);
        var id = await ConversationScenario.StoreAsync(_application, new StoredConversation(sessionId, existing));

        var first = ConversationScenario.ExchangeAsync(visitor, "One tab", id);
        var second = ConversationScenario.ExchangeAsync(visitor, "Other tab", id);
        await model.AllStarted;
        model.Open();
        var results = await Task.WhenAll(first, second);

        Assert.Equal(expectedStored, results.Count(result => result == id));
        Assert.Equal(2 - expectedStored, results.Count(result => result is null));
        Assert.Equal(
            expectedIndexes ?? [.. Enumerable.Range(0, MaxExchanges)],
            await ConversationScenario.ReadIndexesAsync(_application, id));
    }

    [Fact]
    public async Task Keeps_at_most_fifty_conversations_when_two_tabs_start_one_at_once()
    {
        using var model = new GatedChatClient(2);
        await using var gated = CreateGated(model);
        var (visitor, sessionId) = await CreateVisitorWithDocumentAsync(gated.CreateClient);
        await FillSessionAsync(sessionId);

        var first = ConversationScenario.ExchangeAsync(visitor, "One tab");
        var second = ConversationScenario.ExchangeAsync(visitor, "Other tab");
        await model.AllStarted;
        model.Open();
        var results = await Task.WhenAll(first, second);

        var ids = await ReadIdsAsync(sessionId);
        Assert.Equal(MaxConversations, ids.Count);
        Assert.All(results, result => Assert.Contains(result!.Value, ids));
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> CreateGated(GatedChatClient model) =>
        _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IChatClient>(model)));

    private async Task<(HttpClient Client, Guid SessionId)> CreateVisitorWithDocumentAsync(
        Func<HttpClient> createClient)
    {
        var visitor = await ChatScenario.CreateVisitorAsync(createClient);
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("act.pdf", visitor.SessionId, "The law applies."));

        return visitor;
    }

    /// <summary>Fills the session to its limit and returns the id of the oldest conversation.</summary>
    private async Task<Guid> FillSessionAsync(Guid sessionId)
    {
        var start = _application.Time.GetUtcNow().AddHours(-1);
        var ids = new List<Guid>();
        foreach (var minute in Enumerable.Range(0, MaxConversations))
        {
            ids.Add(await ConversationScenario.StoreAsync(
                _application,
                new StoredConversation(sessionId) { UpdatedAt = start.AddSeconds(minute) }));
        }

        return ids[0];
    }

    private Task<List<Guid>> ReadIdsAsync(Guid sessionId) =>
        _application.QueryDatabaseAsync(database => database.Conversations
            .Where(conversation => conversation.SessionId == sessionId)
            .Select(conversation => conversation.Id)
            .ToListAsync(TestContext.Current.CancellationToken));
}
