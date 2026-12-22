namespace Ragtime.Api.Chat;

/// <param name="Index">The number the answer uses for this passage.</param>
public sealed record CitationEvent(int Index, Guid DocumentId, string DocumentName, Guid ChunkId, string Preview);
