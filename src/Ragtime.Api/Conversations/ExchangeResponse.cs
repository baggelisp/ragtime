using Ragtime.Api.Chat;

namespace Ragtime.Api.Conversations;

public sealed record ExchangeResponse(Guid Id, string Question, string Answer, IReadOnlyList<CitationEvent> Citations);
