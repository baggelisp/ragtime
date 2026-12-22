using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;
using static Ragtime.IntegrationTests.Agent.AgentScenario;

namespace Ragtime.IntegrationTests.Agent;

public sealed class AgentSummaryTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer, new Dictionary<string, string?>
    {
        ["Agent:SummaryBatchTokens"] = "100",
        ["Agent:MaxSummaryCalls"] = "3",
    });

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(2, 3, false)]
    [InlineData(9, 3, true)]
    public async Task Summarises_in_parts_within_the_cap(int chunks, int summaryCalls, bool isPartial)
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        // Each chunk is about 80 tokens, so two do not fit into one part.
        var texts = Enumerable.Range(1, chunks)
            .Select(number => $"part{number} " + string.Concat(Enumerable.Repeat("word ", 75)))
            .ToArray();
        var id = await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("long.pdf", sessionId, texts));
        var agentCalls = 0;
        _application.ChatClient.Script = (_, options, _) => Task.FromResult<AIContent[]>(
            options?.Tools is not { Count: > 0 } ? [Text("A partial summary.")]
            : agentCalls++ == 0 ? [Call(Summarize, ("documentId", id.ToString()))]
            : [Text("It is long.")]);

        var events = await EventsAsync(visitor, "Summarise it.");

        Assert.Equal(
            ["summarize_document started long.pdf", "summarize_document finished long.pdf"],
            Steps(events));
        var summaries = _application.ChatClient.Requests
            .Zip(_application.ChatClient.Options)
            .Where(call => call.Second?.Tools is not { Count: > 0 })
            .ToList();
        Assert.Equal(summaryCalls, summaries.Count);
        Assert.All(summaries, call => Assert.Equal(400, call.Second!.MaxOutputTokens));
        Assert.StartsWith("part1 ", summaries[0].First[^1].Text.Split("\n\n")[1]);
        var result = Assert.Single(ToolResults(_application.ChatClient.Requests[^1]));
        Assert.Contains("A partial summary.", result);
        Assert.Equal(isPartial, result.Contains("only the beginning"));
    }

    // llama3.2:3b passes what the visitor called the document rather than its id or name.
    [Theory]
    [InlineData("penalties", "Act - Penalties.pdf")]
    [InlineData("the high-risk systems document", "Act - High-risk systems.pdf")]
    [InlineData("act", null)]
    [InlineData("fines", null)]
    public async Task Takes_a_description_that_fits_exactly_one_document(string description, string? found)
    {
        var (visitor, sessionId) = await ChatScenario.CreateVisitorAsync(_application);
        foreach (var name in (string[])["Act - Penalties.pdf", "Act - High-risk systems.pdf"])
        {
            await ChatScenario.StoreDocumentAsync(_application, new StoredDocument(name, sessionId, "Text."));
        }

        var agentCalls = 0;
        _application.ChatClient.Script = (_, options, _) => Task.FromResult<AIContent[]>(
            options?.Tools is not { Count: > 0 } ? [Text("A summary.")]
            : agentCalls++ == 0 ? [Call(Summarize, ("documentId", description))]
            : [Text("Done.")]);

        var events = await EventsAsync(visitor, "Summarise it.");

        Assert.Equal(
            found is null ? "summarize_document failed -" : $"summarize_document finished {found}",
            Steps(events).Last());
        var result = Assert.Single(ToolResults(_application.ChatClient.Requests[^1]));
        // A model that guessed wrong is given the choices.
        if (found is null) Assert.Contains("Act - Penalties.pdf", result);
    }
}
