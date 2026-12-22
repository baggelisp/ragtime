using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;
using static Ragtime.IntegrationTests.Agent.AgentScenario;

namespace Ragtime.IntegrationTests.Agent;

public sealed class AgentFailureTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string LimitCode = "agent_limit_reached";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Tells_the_model_briefly_when_a_tool_fails_and_goes_on()
    {
        var visitor = await CreateVisitorAsync();
        _application.ChatClient.Script = Replies(
            [Call(Search, ("query", "anything"))],
            [Call(Search)],
            [Text("I could not search.")]);
        _application.EmbeddingGenerator.Failure = new InvalidOperationException("Password=hunter2");

        using var response = await AskAsync(visitor, "Anything?");
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var events = await ChatScenario.ReadEventsAsync(response);

        Assert.Equal(
            ["search_documents started anything", "search_documents failed anything"],
            Steps(events).Take(2));
        Assert.Equal("search_documents failed -", Steps(events).Last());
        Assert.Equal("done", events[^1].Name);
        Assert.DoesNotContain("hunter2", body);
        Assert.DoesNotContain(
            "hunter2",
            string.Concat(ToolResults(_application.ChatClient.Requests[^1])));
    }

    [Fact]
    public async Task Stops_after_six_rounds_of_tools()
    {
        var visitor = await CreateVisitorAsync();
        _application.ChatClient.Script = (_, _, _) =>
            Task.FromResult<AIContent[]>([Call(Search, ("query", "again"))]);

        var events = await EventsAsync(visitor, "Forever?");

        Assert.Equal(6, Steps(events).Count(step => step.Contains(" finished ")));
        Assert.Equal(7, _application.ChatClient.Requests.Count);
        Assert.Equal("error", events[^1].Name);
        Assert.Equal(LimitCode, events[^1].Data.GetProperty("code").GetString());
        Assert.Equal(0, await CountConversationsAsync());
    }

    [Fact]
    public async Task Asks_for_the_answer_without_tools_after_the_sixth_round()
    {
        var visitor = await CreateVisitorAsync();
        _application.ChatClient.Script = (_, options, _) => Task.FromResult<AIContent[]>(
            options?.Tools is { Count: > 0 } ? [Call(Search, ("query", "again"))] : [Text("Enough [1].")]);

        var events = await EventsAsync(visitor, "Forever?");

        Assert.Equal("Enough [1].", Answer(events));
        Assert.Equal("done", events[^1].Name);
    }

    [Fact]
    public async Task Stops_at_the_time_limit()
    {
        var visitor = await CreateVisitorAsync();
        var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var replies = 0;
        _application.ChatClient.Script = async (_, _, cancellationToken) =>
        {
            if (replies++ == 0) return [Call(Search, ("query", "slow"))];

            asked.SetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);

            return [];
        };

        var reading = EventsAsync(visitor, "Slow?");
        await asked.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        _application.Time.Advance(TimeSpan.FromMinutes(5));
        var events = await reading.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.Equal(LimitCode, events[^1].Data.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Cancels_the_model_without_logging_an_error_when_the_visitor_leaves()
    {
        var thinking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var log = new ErrorLog();
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<ILoggerProvider>(log)));
        using var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        var replies = 0;
        _application.ChatClient.Script = async (_, _, cancellationToken) =>
        {
            if (replies++ == 0) return [Call(Search, ("query", "a sample"))];

            try
            {
                thinking.TrySetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);

                return [];
            }
            finally
            {
                finished.TrySetResult(cancellationToken.IsCancellationRequested);
            }
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = System.Net.Http.Json.JsonContent.Create(new { question = "A sample?", mode = "agent" }),
        };

        using (var response = await visitor.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            TestContext.Current.CancellationToken))
        {
            await using var body = await response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken);
            using var reader = new StreamReader(body);
            Assert.Equal("event: tool", await reader.ReadLineAsync(TestContext.Current.CancellationToken));
            // The visitor leaves while the model is thinking, which is after the search.
            await thinking.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        }

        Assert.True(await finished.Task.WaitAsync(Patience, TestContext.Current.CancellationToken));
        await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
        Assert.Empty(log.Messages);
    }

    [Fact]
    public async Task Ends_with_an_error_when_the_model_fails_after_a_tool()
    {
        var visitor = await CreateVisitorAsync();
        var replies = 0;
        _application.ChatClient.Script = (_, _, _) => replies++ == 0
            ? Task.FromResult<AIContent[]>([Call(Search, ("query", "x"))])
            : throw new HttpRequestException("Gone.");

        var events = await EventsAsync(visitor, "Anything?");

        Assert.Equal("generation_failed", events[^1].Data.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("AgentTurnsPerHour")]
    [InlineData("AgentTurnsPerDay")]
    public async Task Allows_a_few_agent_turns_per_client(string limit)
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { [$"RateLimits:{limit}"] = "1" });
        using var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(application, new StoredDocument("sample.pdf", null, "A sample."));

        await EventsAsync(visitor, "First?");
        using var second = await AskAsync(visitor, "Second?");
        using var answer = await ChatScenario.AskAsync(visitor, "Answer mode?");

        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal("rate_limited", await ChatScenario.ReadProblemCodeAsync(second));
        Assert.True(second.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task Counts_every_model_call_of_a_turn_against_the_daily_limit()
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["RateLimits:QuestionsPerDayTotal"] = "2" });
        using var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(application, new StoredDocument("sample.pdf", null, "A sample."));
        application.ChatClient.Script = Replies(
            [Call(Search, ("query", "a"))],
            [Call(Search, ("query", "b"))],
            [Text("Never reached.")]);

        var events = await EventsAsync(visitor, "Costly?");

        Assert.Equal(2, application.ChatClient.Requests.Count);
        Assert.Equal(LimitCode, events[^1].Data.GetProperty("code").GetString());
    }

    private async Task<HttpClient> CreateVisitorAsync()
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("act.pdf", sessionId, "A passage."));

        return visitor;
    }

    private Task<int> CountConversationsAsync() =>
        _application.QueryDatabaseAsync(database => database.Conversations.CountAsync());
}
