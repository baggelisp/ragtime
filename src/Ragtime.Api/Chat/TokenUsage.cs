namespace Ragtime.Api.Chat;

/// <summary>Counts are null when the model server does not report them.</summary>
public sealed record TokenUsage(long? PromptTokens, long? CompletionTokens);
