namespace Ragtime.Api.Chat;

/// <summary>What to look for, on whose behalf, and how many passages to return at most.</summary>
public sealed record PassageQuery(string Text, Guid SessionId, int Count);
