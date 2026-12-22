using System.ComponentModel.DataAnnotations;

namespace Ragtime.Api.Agent;

/// <summary>What one agent turn may use.</summary>
public sealed class AgentOptions
{
    public const string SectionName = "Agent";

    /// <summary>Replies with tool calls. The model is then asked once more, without tools.</summary>
    [Range(1, 20)]
    public int MaxToolRounds { get; set; } = 6;

    /// <summary>Calls of tools, however many a reply asks for. Further ones are refused and do nothing.</summary>
    [Range(1, 100)]
    public int MaxToolCalls { get; set; } = 12;

    [Range(typeof(TimeSpan), "00:00:10", "00:30:00")]
    public TimeSpan TimeLimit { get; set; } = TimeSpan.FromMinutes(3);

    [Range(1, 10)]
    public int PassagesPerSearch { get; set; } = 3;

    /// <summary>
    /// Tokens that a turn's tools may hand to the model, whatever they are: passages, lists, summaries, errors. It keeps the conversation inside
    /// a small model's context window, which would otherwise lose the instructions first.
    /// </summary>
    [Range(500, 100_000)]
    public int ToolTokenBudget { get; set; } = 5000;

    /// <summary>Model calls that all summaries of a turn may make together.</summary>
    [Range(1, 50)]
    public int MaxSummaryCalls { get; set; } = 6;

    /// <summary>Tokens of a document that one summary call reads.</summary>
    [Range(100, 100_000)]
    public int SummaryBatchTokens { get; set; } = 3000;

    [Range(50, 4096)]
    public int SummaryOutputTokens { get; set; } = 400;
}
