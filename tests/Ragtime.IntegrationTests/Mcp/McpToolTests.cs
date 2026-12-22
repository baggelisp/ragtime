using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using Ragtime.Api.Ai;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Mcp;

public sealed class McpToolTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private const string SampleName = "sample.md";
    private const string PrivateName = "private.md";
    private readonly RagtimeApplication _application = new(sqlServer);
    private Guid _sampleId;
    private Guid _privateId;
    private McpClient _client = null!;

    public async ValueTask InitializeAsync()
    {
        _client = await McpScenario.ConnectAsync(_application);
        _sampleId = await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument(SampleName, null, "fines for providers", "duties of deployers"));
        _privateId = await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument(PrivateName, Guid.NewGuid(), "fines in my secret notes"));
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
        await _application.DisposeAsync();
    }

    [Fact]
    public async Task Offers_three_read_only_tools_that_call_their_content_untrusted()
    {
        var tools = await _client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(
            ["list_documents", "read_passage", "search_documents"],
            tools.Select(tool => tool.Name).Order());
        Assert.All(tools, tool =>
        {
            Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint);
            Assert.False(tool.ProtocolTool.Annotations?.DestructiveHint);
            Assert.Contains("untrusted", tool.Description);
        });
    }

    [Fact]
    public async Task Search_returns_sample_passages_only()
    {
        var result = await McpScenario.CallAsync(_client, "search_documents", new() { ["query"] = "fines" });

        var passages = McpScenario.ReadContent(result).GetProperty("passages").EnumerateArray().ToList();
        Assert.Equal(2, passages.Count);
        Assert.All(passages, passage => Assert.Equal(_sampleId, passage.GetProperty("documentId").GetGuid()));
        Assert.Equal("fines for providers", passages[0].GetProperty("text").GetString());
        Assert.Equal(SampleName, passages[0].GetProperty("documentName").GetString());
    }

    // A visitor chooses their own cookie, so no session id may stand for "nobody".
    [Fact]
    public async Task A_visitor_with_an_all_zero_session_stays_private()
    {
        await ChatScenario.StoreDocumentAsync(
            _application,
            new StoredDocument("planted.md", Guid.Empty, "fines planted by a stranger"));

        var result = await McpScenario.CallAsync(_client, "search_documents", new() { ["query"] = "fines" });

        Assert.DoesNotContain("planted.md", McpScenario.ReadNames(result, "passages", "documentName"));
    }

    [Fact]
    public async Task Search_returns_at_most_the_requested_number_of_passages()
    {
        var result = await McpScenario.CallAsync(
            _client,
            "search_documents",
            new() { ["query"] = "fines", ["maxResults"] = 1 });

        Assert.Single(McpScenario.ReadNames(result, "passages", "text"));
    }

    [Theory]
    [InlineData("fines", 0, "max_results_out_of_range")]
    [InlineData("fines", 11, "max_results_out_of_range")]
    [InlineData("  ", 5, "query_missing")]
    public async Task Search_refuses_invalid_arguments(string query, int maxResults, string code)
    {
        var result = await McpScenario.CallAsync(
            _client,
            "search_documents",
            new() { ["query"] = query, ["maxResults"] = maxResults });

        Assert.Contains(code, McpScenario.ReadError(result));
    }

    [Fact]
    public async Task Search_refuses_a_query_that_is_too_long()
    {
        var result = await McpScenario.CallAsync(
            _client,
            "search_documents",
            new() { ["query"] = new string('a', 1001) });

        Assert.Contains("query_too_long", McpScenario.ReadError(result));
    }

    [Fact]
    public async Task Search_says_when_the_model_cannot_be_reached()
    {
        _application.EmbeddingGenerator.Failure = new HttpRequestException("connection refused");

        var result = await McpScenario.CallAsync(_client, "search_documents", new() { ["query"] = "fines" });

        Assert.Contains("model_unavailable", McpScenario.ReadError(result));
    }

    [Fact]
    public async Task Search_says_when_the_model_is_still_downloading()
    {
        await using var downloading = _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.Remove(services.Single(service => service.ServiceType == typeof(IHostedService)
                && service.ImplementationType == typeof(HostedModelReadiness)))));
        await using var client = await McpScenario.ConnectAsync(downloading);

        var result = await McpScenario.CallAsync(client, "search_documents", new() { ["query"] = "fines" });

        Assert.Contains("model_preparing", McpScenario.ReadError(result));
    }

    [Fact]
    public async Task Lists_the_samples_only()
    {
        var result = await McpScenario.CallAsync(_client, "list_documents");

        Assert.Equal([SampleName], McpScenario.ReadNames(result, "documents", "name"));
    }

    [Fact]
    public async Task Reads_a_sample_passage()
    {
        var search = await McpScenario.CallAsync(
            _client,
            "search_documents",
            new() { ["query"] = "duties of deployers", ["maxResults"] = 1 });
        var chunkId = McpScenario.ReadContent(search).GetProperty("passages")[0].GetProperty("chunkId").GetGuid();

        var result = await McpScenario.CallAsync(
            _client,
            "read_passage",
            new() { ["documentId"] = _sampleId, ["chunkId"] = chunkId });

        Assert.Equal("duties of deployers", McpScenario.ReadContent(result).GetProperty("text").GetString());
    }

    [Fact]
    public async Task Does_not_read_a_visitors_passage()
    {
        var chunkId = await _application.QueryDatabaseAsync(database => Task.FromResult(
            database.Chunks.Single(chunk => chunk.DocumentId == _privateId).Id));

        var result = await McpScenario.CallAsync(
            _client,
            "read_passage",
            new() { ["documentId"] = _privateId, ["chunkId"] = chunkId });

        Assert.Contains("passage_not_found", McpScenario.ReadError(result));
    }
}
