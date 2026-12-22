namespace Ragtime.Api.Data.Entities;

public sealed class Document
{
    public const int NameMaxLength = 260;
    public const int FailureCodeMaxLength = 64;
    public const int EmbeddingModelMaxLength = 128;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name { get; init; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Processing;

    /// <summary>Why ingestion failed, as a stable code the front end translates.</summary>
    public string? FailureCode { get; set; }

    /// <summary>The model that embedded the chunks. Vectors of different models are not comparable.</summary>
    public string? EmbeddingModel { get; set; }

    /// <summary>
    /// How often ingestion has started. Counted before the work, so that a document which takes the app down with it
    /// is not tried forever.
    /// </summary>
    public int IngestionAttempts { get; set; }

    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>The visitor who uploaded the document, or null for a preloaded sample.</summary>
    public Guid? SessionId { get; init; }

    public Guid CollectionId { get; set; }

    public DocumentContent? Content { get; set; }

    public List<Chunk> Chunks { get; init; } = [];
}
