using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Ragtime.Api.Documents;

namespace Ragtime.UnitTests.Documents;

public sealed class IsolatedTextExtractorTests
{
    private const int LargestBombBytes = 100_000;

    private static readonly IsolatedTextExtractor Extractor = Create(new DocumentsOptions());

    [Theory]
    [InlineData("a.md", "Γεια σου\nworld 😀")]
    [InlineData("a.txt", "Plain words.")]
    public async Task Returns_the_text_the_child_process_read(string fileName, string content)
    {
        var text = await ExtractAsync(Extractor, fileName, System.Text.Encoding.UTF8.GetBytes(content));

        Assert.Equal(content, text);
    }

    [Fact]
    public async Task Reads_pdf_and_docx_in_the_child_process()
    {
        var pdf = await ExtractAsync(Extractor, "a.pdf", DocumentFiles.Pdf("From a PDF."));
        var docx = await ExtractAsync(Extractor, "a.docx", DocumentFiles.Docx(DocumentFiles.Paragraph("From Word.")));

        Assert.Equal("From a PDF.", pdf);
        Assert.Equal("From Word.", docx);
    }

    [Fact]
    public async Task Passes_on_the_failure_of_the_child_process()
    {
        var exception = await Assert.ThrowsAsync<ExtractionException>(
            () => ExtractAsync(Extractor, "a.pdf", DocumentFiles.Pdf("")));

        Assert.Equal("no_text_found", exception.FailureCode);
    }

    [Fact]
    public async Task Survives_a_small_file_that_expands_beyond_the_memory_limit()
    {
        var bomb = PdfBomb.Create();
        Assert.InRange(bomb.Length, 1, LargestBombBytes);

        var exception = await Assert.ThrowsAsync<ExtractionException>(
            () => ExtractAsync(Extractor, "a.pdf", bomb));

        Assert.Equal("document_too_long", exception.FailureCode);
    }

    [Fact]
    public async Task Stops_a_child_process_that_takes_too_long()
    {
        var impatient = Create(new DocumentsOptions { ExtractionTimeout = TimeSpan.FromMilliseconds(1) });

        var exception = await Assert.ThrowsAsync<ExtractionException>(
            () => ExtractAsync(impatient, "a.txt", "Plain words."u8.ToArray()));

        Assert.Equal("file_unreadable", exception.FailureCode);
    }

    [Fact]
    public void Gives_the_child_process_no_secrets()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__ragtime", "Password=secret");
        var extractor = Create(new DocumentsOptions { ExtractionMemoryLimitBytes = 256 * 1024 * 1024 });

        var startInfo = extractor.CreateStartInfo(DocumentFileType.Pdf);

        Assert.All(
            startInfo.Environment.Keys,
            key => Assert.True(key.StartsWith("DOTNET_", StringComparison.Ordinal) || key == "SystemRoot", key));
        Assert.Equal("10000000", startInfo.Environment["DOTNET_GCHeapHardLimit"]);
        Assert.False(startInfo.UseShellExecute);
    }

    private static IsolatedTextExtractor Create(DocumentsOptions options) => new(
        Options.Create(options),
        NullLogger<IsolatedTextExtractor>.Instance);

    private static Task<string> ExtractAsync(IsolatedTextExtractor extractor, string fileName, byte[] bytes) =>
        extractor.ExtractAsync(
            new DocumentFile(DocumentFileTypes.DecideTypeOrNull(fileName)!.Value, bytes),
            TestContext.Current.CancellationToken);
}
