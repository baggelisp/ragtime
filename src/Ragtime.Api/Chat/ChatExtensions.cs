namespace Ragtime.Api.Chat;

public static class ChatExtensions
{
    public static IHostApplicationBuilder AddChat(this IHostApplicationBuilder builder) => builder;

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder routes) => routes;
}
