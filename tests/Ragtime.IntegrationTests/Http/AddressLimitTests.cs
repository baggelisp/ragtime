using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Ragtime.IntegrationTests.Chat;
using Ragtime.IntegrationTests.Documents;
using Ragtime.IntegrationTests.Infrastructure;
using Ragtime.IntegrationTests.Mcp;

namespace Ragtime.IntegrationTests.Http;

public sealed class AddressLimitTests(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task Caps_the_questions_of_one_address_in_a_day()
    {
        await using var application = Create(("RateLimits:QuestionsPerDay", "2"), ("RateLimits:TrustedProxies", "1"));
        await using var behindProxy = application.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IStartupFilter>(new ProxyConnection())));
        using var client = behindProxy.CreateClient();
        foreach (var _ in Enumerable.Range(0, 2))
        {
            using var allowed = await AskFromAsync(client, "203.0.113.1");
            Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        }

        using var third = await AskFromAsync(client, "203.0.113.1");
        using var neighbour = await AskFromAsync(client, "203.0.113.2");

        await third.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.True(third.Headers.RetryAfter?.Delta > TimeSpan.FromHours(1));
        Assert.Equal(HttpStatusCode.BadRequest, neighbour.StatusCode);
    }

    [Fact]
    public async Task Caps_the_uploads_of_one_address_in_a_day()
    {
        await using var application = Create(("RateLimits:UploadsPerDay", "1"));
        using var visitor = application.CreateClient();
        await visitor.UploadDocumentAsync("first.txt", "Some notes.");

        using var response = await visitor.UploadAsync("second.txt", "More notes.");

        await response.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
    }

    [Fact]
    public async Task Counts_web_and_mcp_questions_together()
    {
        await using var application = Create(("RateLimits:QuestionsPerHour", "2"));
        await using var mcp = await McpScenario.ConnectAsync(application);
        using var web = application.CreateClient();
        using var asked = await ChatScenario.AskAsync(web, null);
        McpScenario.ReadContent(await SearchAsync(mcp));

        using var overWeb = await ChatScenario.AskAsync(web, null);
        var overMcp = await SearchAsync(mcp);

        await overWeb.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.Contains("rate_limited", McpScenario.ReadError(overMcp));
    }

    [Theory]
    [InlineData("RateLimits:QuestionsPerDay")]
    [InlineData("RateLimits:QuestionsPerDayTotal")]
    public async Task Counts_searches_against_the_daily_limits(string limit)
    {
        await using var application = Create((limit, "1"));
        await using var mcp = await McpScenario.ConnectAsync(application);
        McpScenario.ReadContent(await SearchAsync(mcp));

        var second = await SearchAsync(mcp);

        Assert.Contains("rate_limited", McpScenario.ReadError(second));
    }

    [Fact]
    public async Task Does_not_count_tools_without_a_model_as_questions()
    {
        await using var application = Create(("RateLimits:QuestionsPerHour", "1"));
        await using var mcp = await McpScenario.ConnectAsync(application);
        foreach (var _ in Enumerable.Range(0, 3))
        {
            McpScenario.ReadContent(await McpScenario.CallAsync(mcp, "list_documents"));
        }

        var search = await SearchAsync(mcp);

        McpScenario.ReadContent(search);
    }

    [Fact]
    public async Task Limits_tool_calls_without_a_model_on_their_own()
    {
        await using var application = Create(("RateLimits:McpToolCallsPerHour", "2"));
        await using var mcp = await McpScenario.ConnectAsync(application);
        McpScenario.ReadContent(await McpScenario.CallAsync(mcp, "list_documents"));
        McpScenario.ReadContent(await McpScenario.CallAsync(mcp, "list_documents"));

        var third = await McpScenario.CallAsync(mcp, "list_documents");

        Assert.Contains("rate_limited", McpScenario.ReadError(third));
    }

    [Theory]
    [InlineData("GET", "/api/documents")]
    [InlineData("DELETE", "/api/conversations/0198f0a0-0000-7000-8000-000000000000")]
    public async Task Limits_every_api_request_of_an_address(string method, string path)
    {
        await using var application = Create(("RateLimits:ApiRequestsPerMinute", "3"));
        using var client = application.CreateClient();
        foreach (var _ in Enumerable.Range(0, 3))
        {
            using var allowed = await SendAsync(client, method, path);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, allowed.StatusCode);
        }

        using var refused = await SendAsync(client, method, path);
        using var probe = await SendAsync(client, "GET", "/alive");

        await refused.AssertProblemAsync(HttpStatusCode.TooManyRequests, "rate_limited");
        Assert.True(refused.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        Assert.Equal(HttpStatusCode.OK, probe.StatusCode);
    }

    [Fact]
    public async Task Limits_every_mcp_request_of_an_address()
    {
        await using var application = Create(("RateLimits:McpRequestsPerMinute", "2"));
        using var client = application.CreateClient();
        using var first = await SendAsync(client, "GET", "/mcp");
        using var second = await SendAsync(client, "GET", "/mcp");

        using var third = await SendAsync(client, "GET", "/mcp");
        using var api = await SendAsync(client, "GET", "/api/model");

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal(HttpStatusCode.OK, api.StatusCode);
    }

    private RagtimeApplication Create(params (string Key, string Value)[] settings) => new(
        sqlServer,
        settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value));

    private static Task<ModelContextProtocol.Protocol.CallToolResult> SearchAsync(
        ModelContextProtocol.Client.McpClient client) =>
        McpScenario.CallAsync(client, "search_documents", new() { ["query"] = "notes" });

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string path) =>
        client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), TestContext.Current.CancellationToken);

    private static async Task<HttpResponseMessage> AskFromAsync(HttpClient client, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("X-Forwarded-For", address);

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
