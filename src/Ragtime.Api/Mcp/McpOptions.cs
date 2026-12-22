namespace Ragtime.Api.Mcp;

public sealed class McpOptions
{
    public const string SectionName = "Mcp";

    /// <summary><see cref="McpScope.AllDocuments"/> is only for an app on the developer's own machine.</summary>
    public McpScope Scope { get; set; } = McpScope.Samples;
}
