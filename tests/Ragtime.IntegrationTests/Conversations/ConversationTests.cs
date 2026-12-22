using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Conversations;

public sealed class ConversationTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string Conversations = "/api/conversations";
    private const string NotFoundCode = "conversation_not_found";
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Stores_a_finished_exchange_with_its_citations()
    {
        var visitor = await CreateVisitorWithDocumentAsync();
        _application.ChatClient.Answer = "It applies [1].";

        var id = await ConversationScenario.ExchangeAsync(visitor, "  When does it apply?  ");

        var conversation = await ConversationScenario.GetAsync(visitor, $"{Conversations}/{id}");
        Assert.Equal(id, conversation.GetProperty("id").GetGuid());
        Assert.Equal("When does it apply?", conversation.GetProperty("title").GetString());
        var exchange = Assert.Single(conversation.GetProperty("exchanges").EnumerateArray());
        Assert.NotEqual(Guid.Empty, exchange.GetProperty("id").GetGuid());
        Assert.Equal("When does it apply?", exchange.GetProperty("question").GetString());
        Assert.Equal("It applies [1].", exchange.GetProperty("answer").GetString());
        var citation = Assert.Single(exchange.GetProperty("citations").EnumerateArray());
        Assert.Equal(1, citation.GetProperty("index").GetInt32());
        Assert.Equal("act.pdf", citation.GetProperty("documentName").GetString());
        Assert.Equal("The law applies from 2026.", citation.GetProperty("preview").GetString());
    }

    [Fact]
    public async Task Sends_the_last_three_exchanges_with_a_follow_up()
    {
        var visitor = await CreateVisitorWithDocumentAsync();
        Guid? id = null;
        foreach (var number in Enumerable.Range(1, 4))
        {
            _application.ChatClient.Answer = $"Answer {number} [1].";
            id = await ConversationScenario.ExchangeAsync(visitor, $"Question {number}", id);
        }

        _application.ChatClient.Requests.Clear();
        var followUpId = await ConversationScenario.ExchangeAsync(visitor, "Question 5", id);

        Assert.Equal(id, followUpId);
        var prompt = Assert.Single(_application.ChatClient.Requests);
        Assert.Equal(
            ["Question 2", "Answer 2.", "Question 3", "Answer 3.", "Question 4", "Answer 4."],
            prompt.Skip(1).SkipLast(1).Select(message => message.Text));
        Assert.Contains("Question: Question 5", prompt[^1].Text);
        Assert.Equal([0, 1, 2, 3, 4], await ConversationScenario.ReadIndexesAsync(_application, id!.Value));
    }

    [Fact]
    public async Task Searches_with_the_previous_question_and_the_new_one()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument(
                "act.pdf",
                sessionId,
                "penalties fines", "and whom else", "and whom more", "and whom too", "and whom also", "and whom now"));
        var id = await ConversationScenario.ExchangeAsync(visitor, "penalties fines");

        _application.ChatClient.Requests.Clear();
        await ConversationScenario.ExchangeAsync(visitor, "and whom", id);

        Assert.Contains("\npenalties fines\n", Assert.Single(_application.ChatClient.Requests)[^1].Text);
    }

    [Fact]
    public async Task Lists_conversations_newest_first_with_a_cut_title()
    {
        var visitor = await CreateVisitorWithDocumentAsync();
        var longQuestion = new string('q', 100);
        var first = await ConversationScenario.ExchangeAsync(visitor, "First");
        _application.Time.Advance(TimeSpan.FromSeconds(1));
        var second = await ConversationScenario.ExchangeAsync(visitor, longQuestion);
        _application.Time.Advance(TimeSpan.FromSeconds(1));
        await ConversationScenario.ExchangeAsync(visitor, "More", first);

        var list = await ConversationScenario.GetAsync(visitor, Conversations);

        Assert.Equal(
            [first, second],
            list.EnumerateArray().Select(item => (Guid?)item.GetProperty("id").GetGuid()));
        Assert.Equal(longQuestion[..79] + "…", list[1].GetProperty("title").GetString());
        Assert.Equal(_application.Time.GetUtcNow(), list[0].GetProperty("updatedAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Deletes_a_conversation()
    {
        var visitor = await CreateVisitorWithDocumentAsync();
        var id = await ConversationScenario.ExchangeAsync(visitor, "Forget me");

        using var response = await DeleteAsync(visitor, id);
        using var again = await DeleteAsync(visitor, id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(0, await _application.QueryDatabaseAsync(database => database.Messages.CountAsync()));
    }

    [Fact]
    public async Task Hides_a_conversation_from_other_visitors()
    {
        var owner = await CreateVisitorWithDocumentAsync();
        var id = await ConversationScenario.ExchangeAsync(owner, "My secret");
        var stranger = await CreateVisitorWithDocumentAsync();
        _application.ChatClient.Requests.Clear();

        using var read = await stranger.GetAsync($"{Conversations}/{id}", TestContext.Current.CancellationToken);
        using var delete = await DeleteAsync(stranger, id);
        using var ask = await ChatScenario.AskAsync(stranger, "What was asked?", id);
        using var unknown = await ChatScenario.AskAsync(owner, "Anyone?", Guid.NewGuid());
        var list = await ConversationScenario.GetAsync(stranger, Conversations);

        foreach (var response in new[] { read, delete, ask, unknown })
        {
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal(NotFoundCode, await ChatScenario.ReadProblemCodeAsync(response));
        }

        Assert.Empty(list.EnumerateArray());
        Assert.Empty(_application.ChatClient.Requests);
        Assert.Equal([0], await ConversationScenario.ReadIndexesAsync(_application, id!.Value));
    }

    [Fact]
    public async Task Forgets_conversations_a_day_after_they_were_started()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        var now = _application.Time.GetUtcNow();
        await ConversationScenario.StoreAsync(
            _application,
            new StoredConversation(sessionId) { CreatedAt = now.AddHours(-23.9), UpdatedAt = now });
        var recent = await ConversationScenario.StoreAsync(
            _application,
            new StoredConversation(sessionId) { CreatedAt = now.AddHours(-1) });

        _application.Time.Advance(TimeSpan.FromMinutes(15));

        await Documents.DocumentApi.EventuallyAsync(async () =>
            (await ConversationScenario.GetAsync(visitor, Conversations)).GetArrayLength() == 1);
        var list = await ConversationScenario.GetAsync(visitor, Conversations);
        Assert.Equal(recent, list[0].GetProperty("id").GetGuid());
    }

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid? id) =>
        client.DeleteAsync($"{Conversations}/{id}", TestContext.Current.CancellationToken);

    private async Task<HttpClient> CreateVisitorWithDocumentAsync()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("act.pdf", sessionId, "The law applies from 2026."));

        return visitor;
    }
}
