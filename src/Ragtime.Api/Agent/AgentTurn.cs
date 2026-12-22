using Ragtime.Api.Chat;
using Ragtime.Api.Documents;

namespace Ragtime.Api.Agent;

/// <summary>What the tools of one turn share.</summary>
internal sealed class AgentTurn(PassageQuery scope, MeteredChatClient model, int tokenBudget)
{
    public PassageQuery Scope { get; } = scope;

    public MeteredChatClient Model { get; } = model;

    public TurnPassages Passages { get; } = new();

    public int TokensLeft { get; private set; } = tokenBudget;

    public int SummaryCalls { get; set; }

    public int ToolCalls { get; set; }

    public bool HasListedDocuments { get; set; }

    /// <summary>Every tool result passes through here on its way to the model, and is paid for.</summary>
    public string Charge(string result)
    {
        var tokens = TextChunker.CountTokens(result);
        // A result too large to hand over has still used the budget up: making it cost model calls.
        if (tokens > TokensLeft)
        {
            TokensLeft = 0;

            return ToolTexts.NoRoom;
        }

        TokensLeft -= tokens;

        return result;
    }
}
