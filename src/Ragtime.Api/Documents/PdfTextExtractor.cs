using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Ragtime.Api.Documents;

internal static class PdfTextExtractor
{
    public static string Extract(byte[] bytes, ExtractionLimits limits)
    {
        using var document = PdfDocument.Open(bytes);
        var text = new ExtractedText(limits.MaxCharacters);

        foreach (var page in document.GetPages()) text.AddBlock(ContentOrderTextExtractor.GetText(page));

        return text.ToString();
    }
}
