namespace Ragtime.Api.Chat;

/// <param name="ConversationId">Where the exchange was stored, or null when it was not stored.</param>
public sealed record DoneEvent(TokenUsage Usage, Guid? ConversationId);
