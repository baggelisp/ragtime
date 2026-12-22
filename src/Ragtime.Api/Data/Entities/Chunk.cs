using Microsoft.Data.SqlTypes;

namespace Ragtime.Api.Data.Entities;

public sealed class Chunk
{
    /// <summary>The size of text-embedding-3-small. Shorter vectors are zero-padded to it.</summary>
    public const int EmbeddingDimensions = 1536;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid DocumentId { get; init; }

    public Document? Document { get; init; }

    public required int Index { get; init; }

    public required string Text { get; init; }

    public required SqlVector<float> Embedding { get; init; }
}
