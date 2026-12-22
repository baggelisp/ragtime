namespace Ragtime.Api.Conversations;

public sealed record ConversationResponse(Guid Id, string Title, IReadOnlyList<ExchangeResponse> Exchanges);
