namespace Ragtime.Api.Chat;

/// <summary>Everything an answer is made of. A null conversation id starts a new conversation.</summary>
public sealed record AnswerRequest(
    Guid SessionId,
    Guid? ConversationId,
    string Question,
    IReadOnlyList<PastExchange> History,
    IReadOnlyList<Passage> Passages);
