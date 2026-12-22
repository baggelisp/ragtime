using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
namespace Ragtime.IntegrationTests.Mcp;

/// <summary>A real MCP client talking to the test server.</summary>
internal static class McpScenario
{
    public static Task<McpClient> ConnectAsync(WebApplicationFactory<Program> application)
    {
        var httpClient = application.CreateClient();
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(httpClient.BaseAddress!, "/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
            },
            httpClient,
            ownsHttpClient: true);

        return McpClient.CreateAsync(transport, cancellationToken: TestContext.Current.CancellationToken);
    }

    public static async Task<CallToolResult> CallAsync(
        McpClient client,
        string tool,
        Dictionary<string, object?>? arguments = null) =>
        await client.CallToolAsync(tool, arguments, cancellationToken: TestContext.Current.CancellationToken);

    public static JsonElement ReadContent(CallToolResult result)
    {
        Assert.NotEqual(true, result.IsError);

        return result.StructuredContent!.Value;
    }

    public static string ReadError(CallToolResult result)
    {
        Assert.True(result.IsError);

        return Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
    }

    public static IReadOnlyList<string?> ReadNames(CallToolResult result, string list, string property) =>
        [.. ReadContent(result).GetProperty(list).EnumerateArray().Select(item => item.GetProperty(property).GetString())];
}
