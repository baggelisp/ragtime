using System.ComponentModel.DataAnnotations;

namespace Ragtime.Api.Http;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    [Range(1, int.MaxValue)]
    public int QuestionsPerHour { get; set; } = 20;

    /// <summary>
    /// Agent turns one client may start in an hour. A turn also counts as one question.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int AgentTurnsPerHour { get; set; } = 5;

    /// <summary>Keeps one client from using most of the model calls that agent turns share.</summary>
    [Range(1, int.MaxValue)]
    public int AgentTurnsPerDay { get; set; } = 10;

    /// <summary>Model calls all agent turns together may make in a day, summaries included.</summary>
    [Range(1, int.MaxValue)]
    public int AgentModelCallsPerDayTotal { get; set; } = 400;

    [Range(1, int.MaxValue)]
    public int UploadsPerHour { get; set; } = 20;

    /// <summary>Questions all clients together may ask in a day.</summary>
    [Range(1, int.MaxValue)]
    public int QuestionsPerDayTotal { get; set; } = 1000;

    /// <summary>Uploads all clients together may make in a day.</summary>
    [Range(1, int.MaxValue)]
    public int UploadsPerDayTotal { get; set; } = 300;

    /// <summary>
    /// Reverse proxies in front of the app. Only that many entries of X-Forwarded-For, counted from the right, are
    /// trusted, because a visitor can forge the rest. Zero ignores the header.
    /// </summary>
    [Range(0, 5)]
    public int TrustedProxies { get; set; }

    /// <summary>Questions one address may ask in a day, in the web app and over MCP together.</summary>
    [Range(1, int.MaxValue)]
    public int QuestionsPerDay { get; set; } = 50;

    /// <summary>Uploads one address may make in a day.</summary>
    [Range(1, int.MaxValue)]
    public int UploadsPerDay { get; set; } = 20;

    [Range(1, int.MaxValue)]
    public int CollectionsPerHour { get; set; } = 20;

    /// <summary>MCP tool calls of one address, also those that reach no model.</summary>
    [Range(1, int.MaxValue)]
    public int McpToolCallsPerHour { get; set; } = 200;

    /// <summary>Every request under /api. The front end polls while a document is processing.</summary>
    [Range(1, int.MaxValue)]
    public int ApiRequestsPerMinute { get; set; } = 600;

    [Range(1, int.MaxValue)]
    public int McpRequestsPerMinute { get; set; } = 300;
}
