using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Http;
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
            AllDocumentsInDevelopment);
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
    public async Task Refuses_to_start_with_all_documents_outside_development()
    {
        var application = new RagtimeApplication(
            sqlServer,
            new Dictionary<string, string?> { ["Mcp:Scope"] = "AllDocuments" });

        var failure = Assert.Throws<OptionsValidationException>(() => application.CreateClient());

        Assert.Contains("Development", failure.Message);
        await Task.CompletedTask;
    }

    [Theory]
    [InlineData("192.168.1.20", HttpStatusCode.Forbidden)]
    [InlineData("::ffff:10.0.0.5", HttpStatusCode.Forbidden)]
    [InlineData("127.0.0.1", HttpStatusCode.OK)]
    [InlineData("::1", HttpStatusCode.OK)]
    [InlineData("::ffff:127.0.0.1", HttpStatusCode.OK)]
    public async Task Serves_all_documents_to_this_machine_only(string address, HttpStatusCode expected)
    {
        await using var application = new RagtimeApplication(sqlServer, AllDocumentsInDevelopment);
        await using var elsewhere = application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IStartupFilter>(new ProxyConnection(address))));
        using var client = elsewhere.CreateClient();
        using var request = CreateInitializeRequest();

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Refuses_a_body_over_64_kilobytes()
    {
        await using var application = new RagtimeApplication(sqlServer);
        using var client = application.CreateClient();
        using var request = CreateInitializeRequest(padding: new string(' ', 64 * 1024));

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Refuses_to_start_with_all_documents_behind_a_proxy()
    {
        var application = new RagtimeApplication(sqlServer, new Dictionary<string, string?>
        {
            ["environment"] = "Development",
            ["Mcp:Scope"] = "AllDocuments",
            ["RateLimits:TrustedProxies"] = "1",
        });

        var failure = Assert.Throws<OptionsValidationException>(() => application.CreateClient());

        Assert.Contains("Mcp:Scope", failure.Message);
        await Task.CompletedTask;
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
        using var request = CreateInitializeRequest();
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

    private static Dictionary<string, string?> AllDocumentsInDevelopment => new()
    {
        ["environment"] = "Development",
        ["Mcp:Scope"] = "AllDocuments",
    };

    private static HttpRequestMessage CreateInitializeRequest(string padding = "")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = new StringContent(InitializeRequest + padding, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Accept", "application/json, text/event-stream");

        return request;
    }
}
