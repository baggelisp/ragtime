using System.IO.Compression;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Ragtime.UnitTests.Documents;

/// <summary>Small real files, built in memory.</summary>
internal static class DocumentFiles
{
    public static byte[] Pdf(params string[] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var text in pages)
        {
            var page = builder.AddPage(UglyToad.PdfPig.Content.PageSize.A4);
            if (text.Length > 0) page.AddText(text, 12, new PdfPoint(25, 700), font);
        }

        return builder.Build();
    }

    public static byte[] Docx(params OpenXmlElement[] blocks)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var part = document.AddMainDocumentPart();
            part.Document = new Document(new Body(blocks));
        }

        return stream.ToArray();
    }

    /// <summary>A paragraph inside <paramref name="depth"/> content controls, one within the other.</summary>
    public static byte[] NestedDocx(int depth)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document))
        {
            var part = document.AddMainDocumentPart();
            using var writer = new StreamWriter(part.GetStream(FileMode.Create));
            writer.Write("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>");
            for (var level = 0; level < depth; level++) writer.Write("<w:sdt><w:sdtContent>");
            writer.Write("<w:p><w:r><w:t>Deep.</w:t></w:r></w:p>");
            for (var level = 0; level < depth; level++) writer.Write("</w:sdtContent></w:sdt>");
            writer.Write("</w:body></w:document>");
        }

        return stream.ToArray();
    }

    public static Paragraph Paragraph(string text) => new(new Run(new Text(text)));

    public static Table Table(params string[] cells) =>
        new(new TableRow(cells.Select(cell => new TableCell(Paragraph(cell)))));

    public static byte[] Zip(string entryName, int uncompressedBytes)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var entry = archive.CreateEntry(entryName, CompressionLevel.SmallestSize).Open();
            entry.Write(new byte[uncompressedBytes]);
        }

        return stream.ToArray();
    }
}
