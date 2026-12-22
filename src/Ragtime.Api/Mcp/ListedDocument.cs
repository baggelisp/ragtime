namespace Ragtime.Api.Mcp;

/// <summary>A document an MCP client may search.</summary>
public sealed record ListedDocument(Guid DocumentId, string Name, bool IsSample);
