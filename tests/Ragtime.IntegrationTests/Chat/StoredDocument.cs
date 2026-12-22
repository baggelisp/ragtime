using Ragtime.Api.Data.Entities;

namespace Ragtime.IntegrationTests.Chat;

/// <summary>A document to put straight into the database. A null model means the configured one.</summary>
internal sealed record StoredDocument(string Name, Guid? SessionId, params string[] Texts)
{
    public DocumentStatus Status { get; init; } = DocumentStatus.Ready;

    public string? EmbeddingModel { get; init; }

    /// <summary>Null means the sample collection or the default one of the session.</summary>
    public Guid? CollectionId { get; init; }
}
