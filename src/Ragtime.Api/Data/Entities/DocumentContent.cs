namespace Ragtime.Api.Data.Entities;

/// <summary>The uploaded bytes, kept only until ingestion finishes so a restart can resume it.</summary>
public sealed class DocumentContent
{
    public Guid DocumentId { get; init; }

    public required byte[] Bytes { get; init; }
}
