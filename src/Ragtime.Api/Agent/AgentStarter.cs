using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Ragtime.Api.Ai;
using Ragtime.Api.Chat;
using Ragtime.Api.Http;

namespace Ragtime.Api.Agent;

/// <summary>Everything that can refuse an agent turn before its stream starts.</summary>
internal sealed partial class AgentStarter(
    IToolSupport toolSupport,
    PassageSearch passageSearch,
    AgentBudget budget,
    AgentStream agentStream,
    ILogger<AgentStarter> logger)
{
    private const string NotSupportedCode = "agent_not_supported";
    private const string LimitedCode = "agent_rate_limited";

    /// <summary>
    /// The refusal of a turn that the agent limits do not allow. It is asked before the request costs a question.
    /// </summary>
    internal ProblemHttpResult? FindRefusalOrNull(HttpContext context) =>
        budget.FindWaitOrNull(context) is { } wait ? Refuse(context, wait) : null;

    internal async Task<Results<ServerSentEventsResult<object>, ProblemHttpResult>> StartAsync(
        HttpContext context,
        AgentRequest request,
        CancellationToken cancellationToken)
    {
        bool isSupported;
        try
        {
            isSupported = await toolSupport.IsSupportedAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogSupportUnknown(exception);

            return ChatProblems.ModelUnavailable();
        }

        if (!isSupported)
        {
            return ApiProblem.Create(
                StatusCodes.Status409Conflict,
                NotSupportedCode,
                "The answering model cannot use tools.");
        }

        if (!await passageSearch.Searchable(request.Scope).AnyAsync(cancellationToken))
        {
            return ChatProblems.NoDocuments();
        }

        // Asked last, so that a refused request does not use up a turn.
        if (budget.StartTurnOrNull(context) is { } wait) return Refuse(context, wait);

        var events = await agentStream.StartAsync(request, cancellationToken);

        return events is null ? ChatProblems.ModelUnavailable() : TypedResults.ServerSentEvents(events);
    }

    private static ProblemHttpResult Refuse(HttpContext context, TimeSpan wait) => RateLimitExtensions.CreateRejection(
        context,
        wait,
        LimitedCode,
        "Agent mode has reached its limit for now. Try again later, or ask in answer mode.");

    [LoggerMessage(LogLevel.Error, "Could not ask the model server what the model can do.")]
    private partial void LogSupportUnknown(Exception exception);
}
