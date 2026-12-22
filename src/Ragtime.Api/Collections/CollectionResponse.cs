namespace Ragtime.Api.Collections;

public sealed record CollectionResponse(Guid Id, string Name, bool IsSample, int DocumentCount);
