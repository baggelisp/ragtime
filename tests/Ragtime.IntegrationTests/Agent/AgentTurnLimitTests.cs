using System.Net;
using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;
using static Ragtime.IntegrationTests.Agent.AgentScenario;

namespace Ragtime.IntegrationTests.Agent;

/// <summary>What agent turns cost, and what is left for answer mode when they are refused.</summary>
public sealed class AgentTurnLimitTests(SqlServerFixture sqlServer)
{
    private const string RefusedCode = "agent_rate_limited";

    [Theory]
    [InlineData("AgentTurnsPerHour", "QuestionsPerHour")]
    [InlineData("AgentTurnsPerDay", "QuestionsPerDay")]
    [InlineData("AgentTurnsPerHour", "QuestionsPerDayTotal")]
    public async Task A_refused_turn_costs_no_question(string turnLimit, string questionLimit)
    {
        await using var application = Create((turnLimit, "1"), (questionLimit, "2"));
        var visitor = await CreateVisitorAsync(application);

        await EventsAsync(visitor, "First?");
        using var second = await AskAsync(visitor, "Second?");
        using var third = await AskAsync(visitor, "Third?");
        using var answer = await ChatScenario.AskAsync(visitor, "Answer mode?");

        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal(RefusedCode, await ChatScenario.ReadProblemCodeAsync(second));
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Theory]
    [InlineData("1", "10", 0.9, 1)]
    [InlineData("5", "1", 23.9, 24)]
    public async Task Says_when_the_next_turn_can_start(
        string perHour,
        string perDay,
        double atLeastHours,
        double atMostHours)
    {
        await using var application = Create(("AgentTurnsPerHour", perHour), ("AgentTurnsPerDay", perDay));
        var visitor = await CreateVisitorAsync(application);

        await EventsAsync(visitor, "First?");
        using var refused = await AskAsync(visitor, "Second?");
        var wait = refused.Headers.RetryAfter!.Delta!.Value;
        application.Time.Advance(wait);
        using var later = await AskAsync(visitor, "Later?");

        Assert.InRange(wait.TotalHours, atLeastHours, atMostHours);
        Assert.Equal(HttpStatusCode.OK, later.StatusCode);
    }

    [Fact]
    public async Task Leaves_answer_mode_working_when_the_model_calls_of_agents_run_out()
    {
        await using var application = Create(("AgentModelCallsPerDayTotal", "2"));
        var visitor = await CreateVisitorAsync(application);
        application.ChatClient.Script = Replies([Call(Search, ("query", "a"))], [Text("Found [1].")]);

        await EventsAsync(visitor, "First?");
        using var refused = await AskAsync(visitor, "Second?");
        application.ChatClient.Script = null;
        using var answer = await ChatScenario.AskAsync(visitor, "Answer mode?");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal(RefusedCode, await ChatScenario.ReadProblemCodeAsync(refused));
        Assert.InRange(refused.Headers.RetryAfter!.Delta!.Value.TotalHours, 23.9, 24);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task Ends_a_turn_that_runs_out_of_model_calls()
    {
        await using var application = Create(("AgentModelCallsPerDayTotal", "2"));
        var visitor = await CreateVisitorAsync(application);
        application.ChatClient.Script = Replies(
            [Call(Search, ("query", "a"))],
            [Call(Search, ("query", "b"))],
            [Text("Never reached.")]);

        var events = await EventsAsync(visitor, "Costly?");

        Assert.Equal(2, application.ChatClient.Requests.Count);
        Assert.Equal("agent_limit_reached", events[^1].Data.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Ends_a_turn_that_runs_out_of_model_calls_inside_a_summary()
    {
        await using var application = new RagtimeApplication(sqlServer, new Dictionary<string, string?>
        {
            ["RateLimits:AgentModelCallsPerDayTotal"] = "2",
            ["Agent:SummaryBatchTokens"] = "100",
        });
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(application);
        var texts = Enumerable.Repeat(string.Concat(Enumerable.Repeat("word ", 75)), 4).ToArray();
        await ChatScenario.StoreDocumentAsync(application, new StoredDocument("long.pdf", sessionId, texts));
        application.ChatClient.Script = Replies([Call(Summarize, ("documentId", "long.pdf"))], [Text("Part.")]);

        var events = await EventsAsync(visitor, "Summarise it.");

        Assert.Equal(
            ["summarize_document started long.pdf", "summarize_document failed long.pdf"],
            Steps(events));
        Assert.Equal(2, application.ChatClient.Requests.Count);
        Assert.Equal("agent_limit_reached", events[^1].Data.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Counts_a_turn_as_one_question_however_many_calls_it_makes()
    {
        await using var application = Create(("QuestionsPerDayTotal", "2"));
        var visitor = await CreateVisitorAsync(application);
        application.ChatClient.Script = Replies(
            [Call(Search, ("query", "a"))],
            [Call(Search, ("query", "b"))],
            [Text("Found [1].")]);

        var events = await EventsAsync(visitor, "Costly?");
        application.ChatClient.Script = null;
        using var answer = await ChatScenario.AskAsync(visitor, "Answer mode?");

        Assert.Equal("done", events[^1].Name);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    private RagtimeApplication Create(params (string Limit, string Value)[] limits) => new(
        sqlServer,
        limits.ToDictionary(limit => $"RateLimits:{limit.Limit}", limit => (string?)limit.Value));

    private static async Task<HttpClient> CreateVisitorAsync(RagtimeApplication application)
    {
        var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(application, new StoredDocument("sample.pdf", null, "A sample."));

        return visitor;
    }
}
