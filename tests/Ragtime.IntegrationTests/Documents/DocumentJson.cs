namespace Ragtime.IntegrationTests.Documents;

internal sealed record DocumentJson(
    Guid Id,
    string Name,
    string Status,
    string? FailureCode,
    DateTimeOffset CreatedAt,
    bool IsSample,
    Guid CollectionId = default);
