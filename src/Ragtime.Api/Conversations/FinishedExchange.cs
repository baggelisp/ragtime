using Ragtime.Api.Chat;

namespace Ragtime.Api.Conversations;

/// <summary>An answer to store. A null conversation id starts a new conversation.</summary>
public sealed record FinishedExchange(
    Guid SessionId,
    Guid? ConversationId,
    string Question,
    string Answer,
    IReadOnlyList<CitationEvent> Citations);
