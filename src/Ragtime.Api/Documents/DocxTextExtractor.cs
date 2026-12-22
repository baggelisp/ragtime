using System.IO.Compression;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Ragtime.Api.Documents;

internal static class DocxTextExtractor
{
    private const int MaxEntries = 2000;
    private const int BufferSize = 81920;

    // Real documents stay far below this; every open element costs memory.
    private const int MaxElementDepth = 256;

    public static string Extract(byte[] bytes, ExtractionLimits limits)
    {
        CheckUnpackedSizeOrThrow(bytes, limits.MaxUncompressedBytes);

        using var stream = new MemoryStream(bytes, writable: false);
        using var document = WordprocessingDocument.Open(stream, isEditable: false);
        var mainPart = document.MainDocumentPart
            ?? throw new ExtractionException(DocumentFailureCodes.FileUnreadable);

        return ReadParagraphs(mainPart, limits.MaxCharacters);
    }

    /// <summary>
    /// Reads the XML as a stream, so deeply nested markup cannot overflow the stack. Table cells hold paragraphs,
    /// and a text box puts paragraphs inside a paragraph.
    /// </summary>
    private static string ReadParagraphs(MainDocumentPart mainPart, int maxCharacters)
    {
        var text = new ExtractedText(maxCharacters);
        var openParagraphs = new Stack<StringBuilder>();
        var openCharacters = 0;
        using var reader = OpenXmlReader.Create(mainPart);

        while (reader.Read())
        {
            if (reader.Depth > MaxElementDepth) throw new ExtractionException(DocumentFailureCodes.FileUnreadable);

            if (reader.ElementType == typeof(Paragraph))
            {
                if (reader.IsStartElement) openParagraphs.Push(new StringBuilder());
                if (reader.IsEndElement) text.AddBlock(openParagraphs.Pop().ToString());
                continue;
            }

            if (!reader.IsStartElement || !openParagraphs.TryPeek(out var paragraph)) continue;

            var piece = ReadPieceOrNull(reader);
            if (piece is null) continue;

            paragraph.Append(piece);
            openCharacters += piece.Length;
            if (openCharacters > maxCharacters) throw new ExtractionException(DocumentFailureCodes.DocumentTooLong);
        }

        return text.ToString();
    }

    private static string? ReadPieceOrNull(OpenXmlReader reader)
    {
        if (reader.ElementType == typeof(Text)) return reader.GetText();

        if (reader.ElementType == typeof(TabChar)) return "\t";

        return reader.ElementType == typeof(Break) ? "\n" : null;
    }

    /// <summary>Unpacks every entry up to the limit first, so a zip bomb never reaches the parser.</summary>
    private static void CheckUnpackedSizeOrThrow(byte[] bytes, long maxBytes)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

        if (archive.Entries.Count > MaxEntries || archive.Entries.Sum(entry => entry.Length) > maxBytes)
        {
            throw new ExtractionException(DocumentFailureCodes.FileUnreadable);
        }

        // The sizes above are only what the archive claims, so count what really comes out.
        var buffer = new byte[BufferSize];
        var unpacked = 0L;
        foreach (var entry in archive.Entries)
        {
            using var content = entry.Open();
            int read;
            while ((read = content.Read(buffer)) > 0)
            {
                unpacked += read;
                if (unpacked > maxBytes) throw new ExtractionException(DocumentFailureCodes.FileUnreadable);
            }
        }
    }
}
