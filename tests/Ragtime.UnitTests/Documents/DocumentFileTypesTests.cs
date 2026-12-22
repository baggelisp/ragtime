using System.Text;
using Ragtime.Api.Documents;

namespace Ragtime.UnitTests.Documents;

public sealed class DocumentFileTypesTests
{
    private static readonly ExtractionLimits Limits = new(MaxCharacters: 1000, MaxUncompressedBytes: 1_000_000);

    [Theory]
    [InlineData("a.pdf", "Pdf")]
    [InlineData("a.DOCX", "Docx")]
    [InlineData("a.md", "Markdown")]
    [InlineData("a.txt", "Text")]
    [InlineData("a.exe", null)]
    [InlineData("pdf", null)]
    public void Knows_the_supported_extensions(string fileName, string? expected) =>
        Assert.Equal(expected, DocumentFileTypes.DecideTypeOrNull(fileName)?.ToString());

    [Theory]
    [InlineData("a.pdf", "%PDF-1.7 rest", true)]
    [InlineData("a.pdf", "PK rest", false)]
    [InlineData("a.docx", "PK rest", true)]
    [InlineData("a.docx", "%PDF-1.7", false)]
    [InlineData("a.txt", "Plain words.", true)]
    [InlineData("a.md", "PK\u0003\u0004\u0000\u0000", false)]
    public void Checks_the_content_against_the_extension(string fileName, string content, bool expected)
    {
        var type = DocumentFileTypes.DecideTypeOrNull(fileName);

        Assert.NotNull(type);
        Assert.Equal(expected, DocumentFileTypes.MatchesContent(type.Value, Encoding.UTF8.GetBytes(content)));
    }

    [Fact]
    public void Reads_pdf_pages_joined_by_blank_lines()
    {
        var text = Extract("a.pdf", DocumentFiles.Pdf("First page.", "Second page."));

        Assert.Equal("First page.\n\nSecond page.", text);
    }

    [Fact]
    public void Reads_docx_paragraphs_and_table_cells()
    {
        var bytes = DocumentFiles.Docx(
            DocumentFiles.Paragraph("Heading"),
            DocumentFiles.Table("Left cell", "Right cell"),
            DocumentFiles.Paragraph("Ending"));

        Assert.Equal("Heading\n\nLeft cell\n\nRight cell\n\nEnding", Extract("a.docx", bytes));
    }

    [Fact]
    public void Refuses_a_docx_with_markup_nested_too_deeply()
    {
        var bytes = DocumentFiles.NestedDocx(depth: 2000);

        var exception = Assert.Throws<ExtractionException>(() => Extract("a.docx", bytes));

        Assert.Equal("file_unreadable", exception.FailureCode);
    }

    [Theory]
    [InlineData("utf-8")]
    [InlineData("utf-16")]
    [InlineData("utf-16BE")]
    public void Reads_text_with_a_byte_order_mark(string encodingName)
    {
        var encoding = Encoding.GetEncoding(encodingName);
        byte[] bytes = [.. encoding.GetPreamble(), .. encoding.GetBytes("Γεια σου\r\nworld")];

        Assert.Equal("Γεια σου\nworld", Extract("a.txt", bytes));
    }

    public static TheoryData<string, byte[], string> BadFiles => new()
    {
        { "empty.pdf", DocumentFiles.Pdf(""), "no_text_found" },
        { "blank.txt", " \n "u8.ToArray(), "no_text_found" },
        { "broken.pdf", "%PDF-1.7 garbage"u8.ToArray(), "file_unreadable" },
        { "broken.docx", "PK garbage"u8.ToArray(), "file_unreadable" },
        { "other.docx", DocumentFiles.Zip("a.txt", 10), "file_unreadable" },
        { "bomb.docx", DocumentFiles.Zip("word/document.xml", 2_000_000), "file_unreadable" },
        { "binary.txt", [1, 0, 2, 0], "file_unreadable" },
        { "latin.txt", [0x63, 0x61, 0x66, 0xE9], "file_unreadable" },
        { "long.txt", Encoding.UTF8.GetBytes(new string('a', 1001)), "document_too_long" },
        { "long.pdf", DocumentFiles.Pdf(new string('a', 600), new string('b', 600)), "document_too_long" },
        { "long.docx", DocumentFiles.Docx(DocumentFiles.Paragraph(new string('a', 1001))), "document_too_long" },
    };

    [Theory]
    [MemberData(nameof(BadFiles))]
    public void Fails_with_a_stable_code(string fileName, byte[] bytes, string failureCode)
    {
        var exception = Assert.Throws<ExtractionException>(() => Extract(fileName, bytes));

        Assert.Equal(failureCode, exception.FailureCode);
    }

    private static string Extract(string fileName, byte[] bytes) =>
        DocumentFileTypes.ExtractText(
        new DocumentFile(DocumentFileTypes.DecideTypeOrNull(fileName)!.Value, bytes),
        Limits);
}
