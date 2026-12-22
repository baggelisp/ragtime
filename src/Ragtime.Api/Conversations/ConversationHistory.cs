using Ragtime.Api.Chat;

namespace Ragtime.Api.Conversations;

/// <param name="ExchangeCount">How many exchanges the whole conversation has.</param>
/// <param name="Recent">The last few of them, oldest first.</param>
public sealed record ConversationHistory(int ExchangeCount, IReadOnlyList<PastExchange> Recent);
