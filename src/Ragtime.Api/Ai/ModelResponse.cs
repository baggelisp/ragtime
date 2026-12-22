namespace Ragtime.Api.Ai;

public sealed record ModelResponse(AiProvider Provider, string ChatModel, bool IsReady);
