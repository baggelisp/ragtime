namespace Ragtime.Api.Chat;

/// <summary>How a question is answered: from one search, or by a model that uses tools.</summary>
internal static class ChatModes
{
    public const string Answer = "answer";
    public const string Agent = "agent";
}
