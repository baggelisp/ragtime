namespace Ragtime.Api.Chat;

/// <param name="CollectionIds">What to search. Null means everything the visitor sees, an empty list nothing.</param>
public sealed record ChatRequest(string? Question, Guid? ConversationId, Guid[]? CollectionIds);
