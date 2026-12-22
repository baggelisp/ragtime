namespace Ragtime.Api.Chat;

public sealed record ChatRequest(string? Question, Guid? ConversationId);
