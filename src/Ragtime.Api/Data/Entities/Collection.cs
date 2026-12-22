namespace Ragtime.Api.Data.Entities;

/// <summary>A named group of documents that a question can be limited to.</summary>
public sealed class Collection
{
    public const int NameMaxLength = 60;

    /// <summary>The one collection of the preloaded documents. The migration that moved them into it uses it too.</summary>
    public static readonly Guid SampleId = new("0198e9a0-0000-7000-8000-000000000001");

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; init; }

    /// <summary>The visitor who owns it, or null for the collection of the samples.</summary>
    public Guid? SessionId { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public List<Document> Documents { get; init; } = [];
}
