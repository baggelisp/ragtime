namespace Ragtime.Api.Conversations;

public sealed record ConversationSummary(Guid Id, string Title, DateTimeOffset UpdatedAt);
