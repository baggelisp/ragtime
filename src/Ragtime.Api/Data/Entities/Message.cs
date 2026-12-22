namespace Ragtime.Api.Data.Entities;

/// <summary>One exchange: a question and the answer it got.</summary>
public sealed class Message
{
    public const int QuestionMaxLength = 1000;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ConversationId { get; init; }

    public required int Index { get; init; }

    public required string Question { get; init; }

    public required string Answer { get; init; }

    /// <summary>The citations of the answer as JSON, as they were sent.</summary>
    public required string Citations { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
