namespace Ragtime.Api.Conversations;

public static class ConversationLimits
{
    public const int MaxExchanges = 20;
    public const int MaxConversationsPerSession = 50;

    /// <summary>How many earlier exchanges a follow-up question is asked with.</summary>
    public const int HistoryExchanges = 3;
}
