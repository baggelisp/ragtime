using Microsoft.AspNetCore.Http.HttpResults;

namespace Ragtime.Api.Http;

/// <summary>Expected failures: a ProblemDetails with a stable code that the front end translates.</summary>
public static class ApiProblem
{
    private const string CodeExtension = "code";

    public static ProblemHttpResult Create(int statusCode, string code, string detail) =>
        TypedResults.Problem(
            detail: detail,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?> { [CodeExtension] = code });
}
