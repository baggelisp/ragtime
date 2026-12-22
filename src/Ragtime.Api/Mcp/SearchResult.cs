using Ragtime.Api.Chat;

namespace Ragtime.Api.Mcp;

/// <summary>What <c>search_documents</c> returns, closest passage first.</summary>
public sealed record SearchResult(IReadOnlyList<Passage> Passages);
