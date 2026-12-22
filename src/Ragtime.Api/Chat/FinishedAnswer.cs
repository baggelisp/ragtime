namespace Ragtime.Api.Chat;

/// <param name="Passages">What the numbers in the text refer to, the first being number 1.</param>
internal sealed record FinishedAnswer(
    Guid SessionId,
    Guid? ConversationId,
    string Question,
    string Text,
    IReadOnlyList<Passage> Passages,
    TokenUsage Usage);
