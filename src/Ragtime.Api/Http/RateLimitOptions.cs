using System.ComponentModel.DataAnnotations;

namespace Ragtime.Api.Http;

public sealed class RateLimitOptions
{
    public const string SectionName = "RateLimits";

    [Range(1, int.MaxValue)]
    public int QuestionsPerHour { get; set; } = 20;

    /// <summary>
    /// Agent turns one client may start in an hour, on top of counting as questions. A turn makes many model calls.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int AgentTurnsPerHour { get; set; } = 5;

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
}
