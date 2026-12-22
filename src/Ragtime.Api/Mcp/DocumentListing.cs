namespace Ragtime.Api.Mcp;

/// <summary>What <c>list_documents</c> returns.</summary>
public sealed record DocumentListing(IReadOnlyList<ListedDocument> Documents);
