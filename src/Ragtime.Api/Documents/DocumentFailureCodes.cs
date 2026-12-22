namespace Ragtime.Api.Documents;

/// <summary>Why ingestion failed. The front end translates these.</summary>
internal static class DocumentFailureCodes
{
    public const string NoTextFound = "no_text_found";
    public const string FileUnreadable = "file_unreadable";
    public const string DocumentTooLong = "document_too_long";
    public const string IngestionFailed = "ingestion_failed";
}
