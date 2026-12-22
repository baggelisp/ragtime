using Ragtime.Api.Chat;

namespace Ragtime.Api.Agent;

/// <summary>What the tools of one turn share.</summary>
internal sealed class AgentTurn(PassageQuery scope, MeteredChatClient model, int tokenBudget)
{
    public PassageQuery Scope { get; } = scope;

    public MeteredChatClient Model { get; } = model;

    public TurnPassages Passages { get; } = new();

    public int TokensLeft { get; private set; } = tokenBudget;

    public int SummaryCalls { get; set; }

    public void Spend(int tokens) => TokensLeft -= tokens;
}
