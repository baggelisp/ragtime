using Microsoft.AspNetCore.Http.HttpResults;

namespace Ragtime.Api.Ai;

public static class AiEndpoints
{
    public static IEndpointRouteBuilder MapAiEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/model", GetModel).WithTags("Model");

        return routes;
    }

    /// <summary>Tells the front end which model answers, and whether it is still downloading.</summary>
    private static Ok<ModelResponse> GetModel(AiSettings settings, AiReadiness readiness) =>
        TypedResults.Ok(new ModelResponse(settings.Provider, settings.ChatModel, readiness.IsReady));
}
