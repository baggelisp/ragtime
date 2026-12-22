namespace Ragtime.Api.Chat;

/// <param name="Id">The same for the start and the end of one call.</param>
/// <param name="Detail">The search query or the document name, never an id. Null when there is neither.</param>
public sealed record ToolEvent(string Id, string Name, ToolStatus Status, string? Detail);
