namespace Ragtime.Api.Documents;

/// <summary>The full text behind a citation.</summary>
public sealed record PassageResponse(Guid Id, Guid DocumentId, string DocumentName, int Index, string Text);
