namespace Ragtime.Api.Data.Entities;

public sealed class Conversation
{
    public const int TitleMaxLength = 80;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid SessionId { get; init; }

    public required string Title { get; init; }

    /// <summary>Retention counts from here, so that nothing lives on because it is still being asked about.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the last exchange was added.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    public List<Message> Messages { get; init; } = [];
}
