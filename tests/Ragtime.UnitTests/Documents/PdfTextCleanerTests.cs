using Ragtime.Api.Documents;

namespace Ragtime.UnitTests.Documents;

public sealed class PdfTextCleanerTests
{
    [Fact]
    public void Joins_lines_that_the_page_width_broke()
    {
        var pages = PdfTextCleaner.Clean(["The fines\nshall not affect the\nbudget."]);

        Assert.Equal(["The fines shall not affect the budget."], pages);
    }

    [Theory]
    [InlineData("Article 101\nFines for providers")]
    [InlineData("whichever is higher.\n(a) infringed the rules")]
    [InlineData("First paragraph.\n\nsecond paragraph")]
    [InlineData("Items:\n- one\n- two")]
    public void Keeps_breaks_that_carry_structure(string page) =>
        Assert.Equal([page], PdfTextCleaner.Clean([page]));

    [Fact]
    public void Drops_headers_and_footers_that_differ_only_in_the_page_number()
    {
        var pages = PdfTextCleaner.Clean(
        [
            "OJ L, 12.7.2024 EN\nFirst page.\n44/144",
            "EN OJ L, 12.7.2024\nSecond page.\n45/144",
            "OJ L, 12.7.2024 EN\nThird page.\n46/144",
            "EN OJ L, 12.7.2024\nFourth page.\n47/144",
        ]);

        Assert.Equal(["First page.", "Second page.", "Third page.", "Fourth page."], pages);
    }

    [Fact]
    public void Keeps_repeated_lines_in_short_documents()
    {
        string[] pages = ["Invoice\nOne", "Invoice\nTwo"];

        Assert.Equal(pages, PdfTextCleaner.Clean(pages));
    }

    [Fact]
    public void Copes_with_pages_without_text() => Assert.Equal(["", ""], PdfTextCleaner.Clean(["", " \n "]));
}
