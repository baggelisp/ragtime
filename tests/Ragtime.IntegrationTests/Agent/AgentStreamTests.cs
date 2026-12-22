using System.Net;
using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Conversations;
using Ragtime.IntegrationTests.Infrastructure;
using static Ragtime.IntegrationTests.Agent.AgentScenario;

namespace Ragtime.IntegrationTests.Agent;

public sealed class AgentStreamTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Shows_the_search_then_streams_the_answer_with_its_citations()
    {
        var visitor = await CreateVisitorAsync("The law applies from 2026.");
        _application.ChatClient.Script = Replies(
            [Call(Search, ("query", "when the law applies"))],
            [Text("It applies from 2026 [1].")]);

        var events = await EventsAsync(visitor, "When?");

        Assert.Equal(["tool", "tool", "token", "citation", "done"], events.Select(item => item.Name));
        Assert.Equal(
            [
                "search_documents started when the law applies",
                "search_documents finished when the law applies",
            ],
            Steps(events));
        Assert.Equal(events[0].Data.GetProperty("id").GetString(), events[1].Data.GetProperty("id").GetString());
        Assert.Equal("act.pdf", events[3].Data.GetProperty("documentName").GetString());
        var usage = events[^1].Data.GetProperty("usage");
        Assert.Equal(2 * FakeChatClient.PromptTokens, usage.GetProperty("promptTokens").GetInt32());
        Assert.Equal(2 * FakeChatClient.CompletionTokens, usage.GetProperty("completionTokens").GetInt32());

        var id = events[^1].Data.GetProperty("conversationId").GetGuid();
        var stored = await ConversationScenario.GetAsync(visitor, $"/api/conversations/{id}");
        Assert.Equal("It applies from 2026 [1].", stored.GetProperty("exchanges")[0].GetProperty("answer").GetString());
    }

    [Fact]
    public async Task Offers_three_tools_with_an_output_cap_and_the_history()
    {
        var visitor = await CreateVisitorAsync("The law applies from 2026.");
        _application.ChatClient.Script = Replies([Text("First [1].")]);
        var id = (await EventsAsync(visitor, "First question"))[^1].Data.GetProperty("conversationId").GetGuid();
        _application.ChatClient.Requests.Clear();
        _application.ChatClient.Options.Clear();

        await EventsAsync(visitor, "Second question", conversationId: id);

        var options = Assert.Single(_application.ChatClient.Options)!;
        Assert.Equal(700, options.MaxOutputTokens);
        Assert.Equal([List, Search, Summarize], options.Tools!.Select(tool => tool.Name).Order());
        var messages = Assert.Single(_application.ChatClient.Requests)
            .Where(message => message.Role != ChatRole.System);
        Assert.Equal(["First question", "First.", "Second question"], messages.Select(message => message.Text));
    }

    [Fact]
    public async Task Numbers_passages_once_across_searches()
    {
        var visitor = await CreateVisitorAsync("alpha one", "alpha two", "alpha three", "delta four");
        _application.ChatClient.Script = Replies(
            [Call(Search, ("query", "alpha"))],
            [Call(Search, ("query", "delta four alpha"))],
            [Text("Both [1] and [4].")]);

        var events = await EventsAsync(visitor, "What?");

        var results = ToolResults(_application.ChatClient.Requests[^1]);
        Assert.Contains("[1] act.pdf", results[0]);
        Assert.Contains("[3] act.pdf", results[0]);
        // The second search finds one new passage; the two it shares with the first keep their numbers.
        Assert.Contains("[4] act.pdf\ndelta four", results[1]);
        Assert.DoesNotContain("[5]", results[1]);
        var citations = events.Where(item => item.Name == "citation").ToList();
        Assert.Equal([1, 4], citations.Select(item => item.Data.GetProperty("index").GetInt32()));
        Assert.Equal("delta four", citations[1].Data.GetProperty("preview").GetString());
    }

    [Fact]
    public async Task Corrects_a_number_that_points_at_another_passage_than_the_quoted_one()
    {
        var visitor = await CreateVisitorAsync(
            "alpha one",
            "The alpha law does apply to every provider in the union.");
        _application.ChatClient.Script = Replies(
            [Text("Searching [1"), Call(Search, ("query", "alpha one"))],
            [Text("The alpha law does apply to every provider in the union [1].")]);

        var events = await EventsAsync(visitor, "What?");

        var answer = string.Concat(events
            .Where(item => item.Name == "token")
            .Select(item => item.Data.GetProperty("text").GetString()));
        Assert.Equal("Searching [1\n\nThe alpha law does apply to every provider in the union [2].", answer);
        Assert.Equal(2, Assert.Single(events, item => item.Name == "citation").Data.GetProperty("index").GetInt32());
    }

    [Fact]
    public async Task Refuses_a_model_without_tools_but_still_answers_in_answer_mode()
    {
        var visitor = await CreateVisitorAsync("A passage.");
        _application.ToolSupport.IsSupported = false;

        using var agent = await AskAsync(visitor, "Anything?");
        using var answer = await ChatScenario.AskAsync(visitor, "Anything?");

        Assert.Equal(HttpStatusCode.Conflict, agent.StatusCode);
        Assert.Equal("agent_not_supported", await ChatScenario.ReadProblemCodeAsync(agent));
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task Refuses_an_unknown_mode()
    {
        using var visitor = _application.CreateClient();
        using var content = new StringContent(
            "{\"question\":\"Hi\",\"mode\":\"autopilot\"}",
            System.Text.Encoding.UTF8,
            "application/json");

        using var response = await visitor.PostAsync("/api/chat", content, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("mode_invalid", await ChatScenario.ReadProblemCodeAsync(response));
    }

    [Fact]
    public async Task Refuses_a_question_with_nothing_to_search()
    {
        using var visitor = _application.CreateClient();

        using var response = await AskAsync(visitor, "Anything?");

        Assert.Equal("no_documents", await ChatScenario.ReadProblemCodeAsync(response));
        Assert.Empty(_application.ChatClient.Requests);
    }

    [Fact]
    public async Task Answers_502_when_the_model_cannot_be_reached()
    {
        var visitor = await CreateVisitorAsync("A passage.");
        _application.ChatClient.Script = (_, _, _) => throw new HttpRequestException("Gone.");

        using var response = await AskAsync(visitor, "Anything?");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("model_unavailable", await ChatScenario.ReadProblemCodeAsync(response));
    }

    private async Task<HttpClient> CreateVisitorAsync(params string[] passages)
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("act.pdf", sessionId, passages));

        return visitor;
    }
}
