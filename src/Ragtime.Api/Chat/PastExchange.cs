namespace Ragtime.Api.Chat;

/// <summary>An earlier question of the conversation and the answer it got.</summary>
public sealed record PastExchange(string Question, string Answer);
