using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Mcp;

public sealed class McpAccessTests(SqlServerFixture sqlServer)
{
    private const string InitializeRequest = """
        {"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18",
        "capabilities":{},"clientInfo":{"name":"test","version":"1"}}}
        """;

    [Fact]
    public async Task All_documents_includes_visitor_uploads()
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["Mcp:Scope"] = "AllDocuments" });
        await using var client = await McpScenario.ConnectAsync(application);
        var documentId = await ChatScenario.StoreDocumentAsync(
            application,
            new StoredDocument("private.md", Guid.NewGuid(), "my secret notes"));

        var search = await McpScenario.CallAsync(client, "search_documents", new() { ["query"] = "notes" });
        var list = await McpScenario.CallAsync(client, "list_documents");
        var chunkId = McpScenario.ReadContent(search).GetProperty("passages")[0].GetProperty("chunkId").GetGuid();
        var passage = await McpScenario.CallAsync(
            client,
            "read_passage",
            new() { ["documentId"] = documentId, ["chunkId"] = chunkId });

        Assert.Equal(["private.md"], McpScenario.ReadNames(list, "documents", "name"));
        Assert.Equal("my secret notes", McpScenario.ReadContent(passage).GetProperty("text").GetString());
    }

    [Fact]
    public async Task Refuses_to_start_with_all_documents_behind_a_proxy()
    {
        var application = new RagtimeApplication(sqlServer, new Dictionary<string, string?>
        {
            ["Mcp:Scope"] = "AllDocuments",
            ["RateLimits:TrustedProxies"] = "1",
        });

        var failure = Assert.Throws<OptionsValidationException>(() => application.CreateClient());

        Assert.Contains("Mcp:Scope", failure.Message);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Counts_tool_calls_and_nothing_else_against_the_question_limit()
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["RateLimits:QuestionsPerHour"] = "2" });
        await using var client = await McpScenario.ConnectAsync(application);
        foreach (var _ in Enumerable.Range(0, 3))
        {
            await client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);
        }

        var first = await McpScenario.CallAsync(client, "list_documents");
        var second = await McpScenario.CallAsync(client, "list_documents");
        var third = await McpScenario.CallAsync(client, "list_documents");

        McpScenario.ReadContent(first);
        McpScenario.ReadContent(second);
        Assert.Contains("rate_limited", McpScenario.ReadError(third));
    }

    [Fact]
    public async Task Counts_tool_calls_against_the_daily_total()
    {
        await using var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["RateLimits:QuestionsPerDayTotal"] = "1" });
        await using var client = await McpScenario.ConnectAsync(application);

        McpScenario.ReadContent(await McpScenario.CallAsync(client, "list_documents"));
        var second = await McpScenario.CallAsync(client, "list_documents");

        Assert.Contains("rate_limited", McpScenario.ReadError(second));
    }

    [Theory]
    [InlineData("https://attacker.example", HttpStatusCode.Forbidden)]
    [InlineData("null", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost.attacker.example", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost:6274", HttpStatusCode.OK)]
    [InlineData("http://127.0.0.1:5180", HttpStatusCode.OK)]
    [InlineData("http://[::1]:5180", HttpStatusCode.OK)]
    [InlineData(null, HttpStatusCode.OK)]
    public async Task Accepts_browser_requests_from_this_machine_only(string? origin, HttpStatusCode expected)
    {
        await using var application = new RagtimeApplication(sqlServer);
        using var client = application.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(InitializeRequest, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Accept", "application/json, text/event-stream");
        if (origin is not null) request.Headers.Add("Origin", origin);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    // The front end answers every unknown GET, which a client would take for an event stream.
    [Fact]
    public async Task Offers_no_event_stream()
    {
        await using var application = new RagtimeApplication(sqlServer);
        using var client = application.CreateClient();

        using var response = await client.GetAsync("/mcp", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }
}
