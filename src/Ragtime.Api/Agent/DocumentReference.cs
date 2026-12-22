namespace Ragtime.Api.Agent;

/// <summary>Finds the document that a model means when it writes a name or a description instead of an id.</summary>
internal static class DocumentReference
{
    private static readonly char[] Separators = [' ', '.', ',', '_', '"', '\''];
    private static readonly string[] FillerWords = ["the", "a", "document", "file", "pdf", "about", "on"];

    /// <summary>Null when no name fits, or when several do.</summary>
    public static FoundDocument? FindOrNull(IReadOnlyList<FoundDocument> documents, string reference)
    {
        var exact = documents.FirstOrDefault(
            document => string.Equals(document.Name, reference, StringComparison.OrdinalIgnoreCase));
        if (exact is not null) return exact;

        var words = Split(reference).Except(FillerWords, StringComparer.OrdinalIgnoreCase).ToList();
        if (words.Count == 0) return null;

        // Whole words only: "act" must not find "contract.pdf".
        var fitting = documents
            .Where(document => !words.Except(Split(document.Name), StringComparer.OrdinalIgnoreCase).Any())
            .Take(2)
            .ToList();

        return fitting is [var only] ? only : null;
    }

    private static string[] Split(string text) => text.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
}
