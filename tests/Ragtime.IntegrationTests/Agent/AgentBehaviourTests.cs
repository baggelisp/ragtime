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

public sealed class AgentBehaviourTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Fact]
    public async Task Requires_a_tool_on_the_first_call_only()
    {
        var visitor = await CreateVisitorAsync("A passage.");
        _application.ChatClient.Script = Replies([Call(Search, ("query", "a passage"))], [Text("Found [1].")]);

        await EventsAsync(visitor, "Anything?");

        Assert.IsType<RequiredChatToolMode>(_application.ChatClient.Options[0]!.ToolMode);
        Assert.IsNotType<RequiredChatToolMode>(_application.ChatClient.Options[1]!.ToolMode);
    }

    [Theory]
    [InlineData(false, "generation_failed")]
    [InlineData(true, "agent_limit_reached")]
    public async Task Does_not_take_words_before_a_tool_call_for_the_answer(bool keepsCalling, string code)
    {
        var visitor = await CreateVisitorAsync("A passage.");
        var replies = 0;
        // Each call is a new one: the loop does not run the same one twice.
        _application.ChatClient.Script = (_, _, _) => Task.FromResult<AIContent[]>(
            replies++ == 0 || keepsCalling
                ? [Text("Let me search."), Call(Search, ("query", "a passage"))]
                : [Text(" ")]);

        var events = await EventsAsync(visitor, "Anything?");

        Assert.Equal("error", events[^1].Name);
        Assert.Equal(code, events[^1].Data.GetProperty("code").GetString());
        Assert.Equal(0, await _application.QueryDatabaseAsync(database => database.Conversations.CountAsync()));
    }

    [Fact]
    public async Task Fails_to_summarise_a_document_without_text()
    {
        var visitor = await CreateVisitorAsync();
        _application.ChatClient.Script = Replies([Call(Summarize, ("documentId", "act.pdf"))], [Text("Nothing.")]);

        var events = await EventsAsync(visitor, "Summarise it.");

        Assert.Equal("summarize_document failed act.pdf", Steps(events).Last());
        // Two calls of the turn and none for a summary.
        Assert.Equal(2, _application.ChatClient.Requests.Count);
    }

    [Fact]
    public async Task Records_a_failure_to_name_what_a_tool_is_about()
    {
        using var log = new ErrorLog(LogLevel.Warning);
        await using var application = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<ILoggerProvider>(log)));
        using var visitor = application.CreateClient();
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("sample.pdf", null, "A sample."));
        _application.ChatClient.Script = Replies(
            [Call(Summarize, ("documentId", new Unreadable()))],
            [Text("Sorry.")]);

        var events = await EventsAsync(visitor, "Summarise it.");

        Assert.Equal(["summarize_document started -", "summarize_document failed -"], Steps(events));
        Assert.Equal("done", events[^1].Name);
        Assert.Contains(log.Messages, message => message.Contains("summarize_document"));
    }

    private async Task<HttpClient> CreateVisitorAsync(params string[] passages)
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        await ChatScenario.StoreDocumentAsync(_application, new StoredDocument("act.pdf", sessionId, passages));

        return visitor;
    }

    /// <summary>Stands for whatever fails while the tool's subject is worked out, such as the database.</summary>
    private sealed class Unreadable
    {
        public override string ToString() => throw new InvalidOperationException("Unreadable.");
    }
}
