namespace Ragtime.Api.Documents;

/// <summary>Everything that differs between the supported file types.</summary>
internal static class DocumentFileTypes
{
    private static readonly Dictionary<DocumentFileType, FileTypeDefinition> Definitions = new()
    {
        [DocumentFileType.Pdf] = new(".pdf", bytes => bytes.AsSpan().StartsWith("%PDF-"u8), PdfTextExtractor.Extract),
        [DocumentFileType.Docx] = new(".docx", bytes => bytes.AsSpan().StartsWith("PK"u8), DocxTextExtractor.Extract),
        [DocumentFileType.Markdown] = new(".md", PlainTextExtractor.IsText, PlainTextExtractor.Extract),
        [DocumentFileType.Text] = new(".txt", PlainTextExtractor.IsText, PlainTextExtractor.Extract),
    };

    public static DocumentFileType? DecideTypeOrNull(string fileName)
    {
        var extension = Path.GetExtension(fileName);

        return Definitions
            .Where(definition => definition.Value.Extension.Equals(extension, StringComparison.OrdinalIgnoreCase))
            .Select(definition => (DocumentFileType?)definition.Key)
            .FirstOrDefault();
    }

    public static bool MatchesContent(DocumentFileType type, byte[] bytes) => Definitions[type].MatchesContent(bytes);

    /// <summary>The text of the file with line feeds as line ends, or an <see cref="ExtractionException"/>.</summary>
    public static string ExtractText(DocumentFile file, ExtractionLimits limits)
    {
        var text = ReadText(file, limits)
            .ReplaceLineEndings("\n")
            .Replace("\0", string.Empty)
            .Trim();

        if (text.Length == 0) throw new ExtractionException(DocumentFailureCodes.NoTextFound);

        if (text.Length > limits.MaxCharacters) throw new ExtractionException(DocumentFailureCodes.DocumentTooLong);

        return text;
    }

    private static string ReadText(DocumentFile file, ExtractionLimits limits)
    {
        try
        {
            return Definitions[file.Type].Extract(file.Bytes, limits);
        }
        catch (Exception exception) when (exception is not (ExtractionException or OutOfMemoryException))
        {
            // The parsers throw many unrelated exception types on damaged files.
            throw new ExtractionException(DocumentFailureCodes.FileUnreadable, exception);
        }
    }

    private sealed record FileTypeDefinition(
        string Extension,
        Func<byte[], bool> MatchesContent,
        Func<byte[], ExtractionLimits, string> Extract);
}
