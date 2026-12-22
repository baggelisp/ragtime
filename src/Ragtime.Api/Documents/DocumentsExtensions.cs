namespace Ragtime.Api.Documents;

public static class DocumentsExtensions
{
    public static IHostApplicationBuilder AddDocuments(this IHostApplicationBuilder builder) => builder;

    public static IEndpointRouteBuilder MapDocumentsEndpoints(this IEndpointRouteBuilder routes) => routes;
}
