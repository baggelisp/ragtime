using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Ragtime.Api.Documents;

internal static class PdfTextExtractor
{
    public static string Extract(byte[] bytes, ExtractionLimits limits)
    {
        using var document = PdfDocument.Open(bytes);
        var pages = new List<string>();
        var characterCount = 0;

        foreach (var page in document.GetPages())
        {
            pages.Add(ContentOrderTextExtractor.GetText(page));
            characterCount += pages[^1].Length;

            if (characterCount > limits.MaxCharacters) throw new ExtractionException(DocumentFailureCodes.DocumentTooLong);
        }

        var text = new ExtractedText(limits.MaxCharacters);
        foreach (var page in PdfTextCleaner.Clean(pages)) text.AddBlock(page);

        return text.ToString();
    }
}
