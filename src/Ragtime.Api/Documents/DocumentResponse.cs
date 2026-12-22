using System.Linq.Expressions;
using Ragtime.Api.Data.Entities;

namespace Ragtime.Api.Documents;

public sealed record DocumentResponse(
    Guid Id,
    string Name,
    DocumentStatus Status,
    string? FailureCode,
    DateTimeOffset CreatedAt,
    bool IsSample,
    Guid CollectionId)
{
    internal static Expression<Func<Document, DocumentResponse>> Projection { get; } = document =>
        new DocumentResponse(
            document.Id,
            document.Name,
            document.Status,
            document.FailureCode,
            document.CreatedAt,
            document.SessionId == null,
            document.CollectionId);
}
