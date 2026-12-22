using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Ragtime.IntegrationTests.Chat;

namespace Ragtime.IntegrationTests.Agent;

/// <summary>Asking in agent mode, and scripting what the model does.</summary>
internal static class AgentScenario
{
    public const string Search = "search_documents";
    public const string List = "list_documents";
    public const string Summarize = "summarize_document";

    public static Task<HttpResponseMessage> AskAsync(
        HttpClient client,
        string question,
        Guid[]? collectionIds = null,
        Guid? conversationId = null) =>
        client.PostAsJsonAsync(
            "/api/chat",
            new { question, mode = "agent", collectionIds, conversationId },
            TestContext.Current.CancellationToken);

    public static async Task<IReadOnlyList<(string Name, JsonElement Data)>> EventsAsync(
        HttpClient client,
        string question,
        Guid[]? collectionIds = null,
        Guid? conversationId = null)
    {
        using var response = await AskAsync(client, question, collectionIds, conversationId);
        response.EnsureSuccessStatusCode();

        return await ChatScenario.ReadEventsAsync(response);
    }

    public static FunctionCallContent Call(string tool, params (string Name, object? Value)[] arguments) => new(
        Guid.NewGuid().ToString("N"),
        tool,
        arguments.ToDictionary(argument => argument.Name, argument => argument.Value));

    public static TextContent Text(string text) => new(text);

    /// <summary>The model makes one reply after the other; the last one repeats.</summary>
    public static Func<IReadOnlyList<ChatMessage>, ChatOptions?, CancellationToken, Task<AIContent[]>> Replies(
        params AIContent[][] replies)
    {
        var next = 0;

        return (_, _, _) => Task.FromResult(replies[Math.Min(next++, replies.Length - 1)]);
    }

    /// <summary>Everything the tools have told the model.</summary>
    public static IReadOnlyList<string> ToolResults(IReadOnlyList<ChatMessage> messages) =>
    [
        .. messages
            .SelectMany(message => message.Contents)
            .OfType<FunctionResultContent>()
            .Select(content => content.Result?.ToString() ?? string.Empty),
    ];

    /// <summary>Each tool event as "name status detail".</summary>
    public static IEnumerable<string> Steps(IEnumerable<(string Name, JsonElement Data)> events) =>
        events.Where(item => item.Name == "tool").Select(item => string.Join(
            ' ',
            item.Data.GetProperty("name").GetString(),
            item.Data.GetProperty("status").GetString(),
            item.Data.GetProperty("detail").GetString() ?? "-"));

    public static string Answer(IEnumerable<(string Name, JsonElement Data)> events) => string.Concat(
        events.Where(item => item.Name == "token").Select(item => item.Data.GetProperty("text").GetString()));
}
