using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;
using static Ragtime.IntegrationTests.Agent.AgentScenario;

namespace Ragtime.IntegrationTests.Agent;

/// <summary>What the tools of one turn may do and hand to the model, however much the model asks of them.</summary>
public sealed class AgentToolCapTests(SqlServerFixture sqlServer)
{
    private const string NoMoreCalls = "No more tool calls";
    private const string NoRoom = "No room";

    // A budget of 500 tokens is at most this many characters of the plain words used here.
    private const int BudgetCharacters = 3000;

    [Theory]
    [InlineData(null, 12)]
    [InlineData("2", 2)]
    public async Task Runs_only_so_many_of_the_calls_in_a_turn(string? setting, int allowed)
    {
        await using var application = Create(("Agent:MaxToolCalls", setting));
        var (visitor, _) = await CreateVisitorAsync(application, "alpha one");
        var embedded = application.EmbeddingGenerator.Calls;
        application.ChatClient.Script = (_, options, _) => Task.FromResult<AIContent[]>(
            options?.Tools is { Count: > 0 }
                ? [.. Enumerable.Range(0, 40).Select(_ => Call(Search, ("query", "alpha")))]
                : [Text("Enough [1].")]);

        var events = await EventsAsync(visitor, "All of it?");

        Assert.Equal(allowed * 2, Steps(events).Count());
        Assert.Equal(allowed, application.EmbeddingGenerator.Calls - embedded);
        var results = ToolResults(application.ChatClient.Requests[^1]);
        Assert.Equal(240, results.Count);
        var refusal = Assert.Single(results.Skip(allowed).Distinct());
        Assert.Contains(NoMoreCalls, refusal);
        Assert.InRange(refusal.Length, 1, 100);
        Assert.Equal("done", events[^1].Name);
    }

    [Fact]
    public async Task Counts_repeated_passages_and_reminders_against_the_budget()
    {
        await using var application = Create(("Agent:ToolTokenBudget", "500"));
        var (visitor, _) = await CreateVisitorAsync(application, "alpha one", "alpha two", "alpha three");
        var embedded = application.EmbeddingGenerator.Calls;
        application.ChatClient.Script = Replies(
            [.. Enumerable.Range(0, 12).Select(_ => Call(Search, ("query", "alpha")))],
            [Text("Enough [1].")]);

        await EventsAsync(visitor, "Again and again?");

        var results = ToolResults(application.ChatClient.Requests[^1]);
        Assert.Contains("alpha one", results[0]);
        Assert.Contains(NoRoom, results[^1]);
        Assert.DoesNotContain("[1]", results[^1]);
        Assert.InRange(results.Where(result => !result.Contains(NoRoom)).Sum(result => result.Length), 1, BudgetCharacters);
        Assert.InRange(application.EmbeddingGenerator.Calls - embedded, 1, 11);
    }

    [Fact]
    public async Task Gives_the_list_of_documents_once_a_turn()
    {
        await using var application = Create();
        var (visitor, _) = await CreateVisitorAsync(application, "alpha one");
        application.ChatClient.Script = Replies(
            [Call(List)],
            [Call(List), Call(Summarize, ("documentId", "nothing like it"))],
            [Text("Done.")]);

        await EventsAsync(visitor, "Which?");

        var results = ToolResults(application.ChatClient.Requests[^1]);
        Assert.Contains("act.pdf", results[0]);
        Assert.DoesNotContain("act.pdf", results[1]);
        Assert.DoesNotContain("act.pdf", results[2]);
        Assert.Contains("There is no such document.", results[2]);
    }

    [Fact]
    public async Task Cuts_a_list_that_is_longer_than_the_budget()
    {
        await using var application = Create(("Agent:ToolTokenBudget", "500"));
        var (visitor, sessionId) = await CreateVisitorAsync(application, "alpha one");
        foreach (var number in Enumerable.Range(1, 40))
        {
            await ChatScenario.StoreDocumentAsync(
                application,
                new StoredDocument($"another report number {number}.pdf", sessionId, "text"));
        }

        application.ChatClient.Script = Replies([Call(List)], [Text("Many.")]);

        await EventsAsync(visitor, "Which?");

        var list = Assert.Single(ToolResults(application.ChatClient.Requests[^1]));
        Assert.Contains("act.pdf", list);
        Assert.Contains("more documents", list);
        Assert.InRange(list.Length, 1, BudgetCharacters);
    }

    [Fact]
    public async Task Counts_error_texts_against_the_budget()
    {
        await using var application = Create(("Agent:ToolTokenBudget", "500"), ("Agent:MaxToolCalls", "60"));
        var (visitor, _) = await CreateVisitorAsync(application, "alpha one");
        application.ChatClient.Script = Replies(
            [.. Enumerable.Range(0, 60).Select(_ => Call(Summarize, ("documentId", "nothing like it")))],
            [Text("Done.")]);

        await EventsAsync(visitor, "Which?");

        Assert.Contains(NoRoom, ToolResults(application.ChatClient.Requests[^1])[^1]);
    }

    [Theory]
    [InlineData(300, false)]
    [InlineData(800, true)]
    public async Task Stops_summarising_when_the_budget_runs_out(int summaryWords, bool isTooLong)
    {
        await using var application = Create(("Agent:ToolTokenBudget", "500"));
        var (visitor, _) = await CreateVisitorAsync(application, "alpha one");
        var summary = string.Concat(Enumerable.Repeat("word ", summaryWords));
        var turns = 0;
        var summaries = 0;
        application.ChatClient.Script = (_, options, _) =>
        {
            if (options?.Tools is not { Count: > 0 })
            {
                summaries++;

                return Task.FromResult<AIContent[]>([Text(summary)]);
            }

            return Task.FromResult<AIContent[]>(turns++ < 2
                ? [Call(Summarize, ("documentId", "act.pdf"))]
                : [Text("Done.")]);
        };

        var events = await EventsAsync(visitor, "Summarise it twice.");

        Assert.Equal(1, summaries);
        Assert.Equal("summarize_document failed act.pdf", Steps(events).Last());
        var results = ToolResults(application.ChatClient.Requests[^1]);
        Assert.Equal(isTooLong, results[0].Contains(NoRoom));
        Assert.InRange(results.Sum(result => result.Length), 1, BudgetCharacters);
    }

    private RagtimeApplication Create(params (string Key, string? Value)[] settings) => new(
        sqlServer,
        settings.Where(setting => setting.Value is not null).ToDictionary(setting => setting.Key, setting => setting.Value));

    private static async Task<(HttpClient Client, Guid SessionId)> CreateVisitorAsync(
        RagtimeApplication application,
        params string[] passages)
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(application);
        await ChatScenario.StoreDocumentAsync(application, new StoredDocument("act.pdf", sessionId, passages));

        return (visitor, sessionId);
    }
}
