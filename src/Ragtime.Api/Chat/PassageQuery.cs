namespace Ragtime.Api.Chat;

/// <summary>
/// What to look for, on whose behalf, and how many passages to return at most. A null session sees the samples only.
/// </summary>
public sealed record PassageQuery(string Text, Guid? SessionId, int Count)
{
    /// <summary>Searches the uploads of every visitor too. Only for an app that nobody else can reach.</summary>
    public bool IncludesEverySession { get; init; }

    /// <summary>
    /// Limits the search to these collections; null searches all of them. An id of a collection that the session
    /// cannot see finds nothing.
    /// </summary>
    public IReadOnlyList<Guid>? CollectionIds { get; init; }
}
