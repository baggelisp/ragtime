using Ragtime.Api.Data.Entities;
using Ragtime.Api.Documents;

namespace Ragtime.UnitTests.Documents;

public sealed class DocumentNameTests
{
    [Theory]
    [InlineData("report.pdf", "report.pdf")]
    [InlineData("../../etc/passwd.txt", "passwd.txt")]
    [InlineData(@"C:\Users\someone\Αναφορά.docx", "Αναφορά.docx")]
    [InlineData("  no\u0000tes\r\n\t.md ", "notes.md")]
    public void Keeps_only_the_printable_last_segment(string fileName, string expected) =>
        Assert.Equal(expected, DocumentName.Clean(fileName));

    [Fact]
    public void Trims_a_long_name_but_keeps_the_extension()
    {
        var name = DocumentName.Clean(new string('a', 400) + ".pdf");

        Assert.Equal(Document.NameMaxLength, name.Length);
        Assert.EndsWith("a.pdf", name);
    }

    [Fact]
    public void Does_not_cut_a_character_in_half()
    {
        var name = DocumentName.Clean(string.Concat(Enumerable.Repeat("😀", 200)) + ".md");

        Assert.True(name.Length <= Document.NameMaxLength);
        Assert.False(char.IsHighSurrogate(name[^4]));
    }
}
