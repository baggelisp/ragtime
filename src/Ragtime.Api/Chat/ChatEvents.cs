using System.Net.ServerSentEvents;

namespace Ragtime.Api.Chat;

/// <summary>The server-sent events of an answer, by name.</summary>
internal static class ChatEvents
{
    private const string TokenName = "token";
    private const string CitationName = "citation";
    private const string DoneName = "done";
    private const string ErrorName = "error";
    private const string ToolName = "tool";

    public static SseItem<object> Token(string text) => new(new TokenEvent(text), TokenName);

    public static SseItem<object> Citation(CitationEvent citation) => new(citation, CitationName);

    public static SseItem<object> Done(TokenUsage usage, Guid? conversationId) =>
        new(new DoneEvent(usage, conversationId), DoneName);

    public static SseItem<object> Error(string code) => new(new ErrorEvent(code), ErrorName);

    public static SseItem<object> Tool(ToolEvent step) => new(step, ToolName);
}
