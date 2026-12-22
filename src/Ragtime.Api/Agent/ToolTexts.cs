namespace Ragtime.Api.Agent;

/// <summary>The fixed texts a model gets instead of a result. They are short, because they are not budgeted.</summary>
internal static class ToolTexts
{
    public const string NoRoom = "No room for more results. Answer from what you have.";

    public const string NoMoreCalls = "No more tool calls are allowed. Answer from what you have.";
}
