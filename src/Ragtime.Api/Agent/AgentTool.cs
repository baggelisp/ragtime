using Microsoft.Extensions.AI;

namespace Ragtime.Api.Agent;

/// <param name="DecideDetailAsync">What the visitor is told the call is about, or null.</param>
internal sealed record AgentTool(
    AIFunction Function,
    Func<AIFunctionArguments, CancellationToken, Task<string?>> DecideDetailAsync);
