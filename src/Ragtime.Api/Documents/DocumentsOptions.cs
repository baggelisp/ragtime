using System.ComponentModel.DataAnnotations;

namespace Ragtime.Api.Documents;

public sealed class DocumentsOptions
{
    public const string SectionName = "Documents";

    [Range(1, 100)]
    public int MaxFilesPerSession { get; set; } = 5;

    [Range(1, 100 * 1024 * 1024)]
    public int MaxFileBytes { get; set; } = 10 * 1024 * 1024;

    [Range(16, 8000)]
    public int ChunkTokens { get; set; } = 800;

    [Range(0, 4000)]
    public int OverlapTokens { get; set; } = 100;

    [Range(1, int.MaxValue)]
    public int MaxExtractedCharacters { get; set; } = 2_000_000;

    /// <summary>How large a zipped document may be once unpacked.</summary>
    [Range(1, long.MaxValue)]
    public long MaxUncompressedBytes { get; set; } = 100 * 1024 * 1024;

    /// <summary>How long an upload is kept.</summary>
    [Range(typeof(TimeSpan), "00:01:00", "365.00:00:00")]
    public TimeSpan Retention { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Folder of preloaded documents, relative to the content root. It may be missing.</summary>
    public string SamplesPath { get; set; } = "samples";
}
