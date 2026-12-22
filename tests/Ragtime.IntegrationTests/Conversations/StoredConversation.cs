namespace Ragtime.IntegrationTests.Conversations;

/// <summary>A conversation to put straight into the database. A null time means now.</summary>
internal sealed record StoredConversation(Guid SessionId, int Exchanges = 1)
{
    public string Title { get; init; } = "Stored";

    public DateTimeOffset? UpdatedAt { get; init; }

    public DateTimeOffset? CreatedAt { get; init; }
}
