namespace Ragtime.Api.Documents;

/// <summary>The file cannot be turned into text. The code is one of <see cref="DocumentFailureCodes"/>.</summary>
internal sealed class ExtractionException(string failureCode, Exception? innerException = null)
    : Exception($"Text extraction failed: {failureCode}.", innerException)
{
    public string FailureCode { get; } = failureCode;
}
