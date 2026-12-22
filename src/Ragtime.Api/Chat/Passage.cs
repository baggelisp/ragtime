namespace Ragtime.Api.Chat;

/// <summary>A stored chunk that search found, with what is needed to cite it.</summary>
public sealed record Passage(Guid DocumentId, string DocumentName, Guid ChunkId, string Text);
