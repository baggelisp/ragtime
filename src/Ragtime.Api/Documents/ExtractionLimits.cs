namespace Ragtime.Api.Documents;

/// <param name="MaxCharacters">Longest text a document may hold.</param>
/// <param name="MaxUncompressedBytes">Largest size a zipped document may unpack to.</param>
internal sealed record ExtractionLimits(int MaxCharacters, long MaxUncompressedBytes);
