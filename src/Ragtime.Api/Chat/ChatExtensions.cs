namespace Ragtime.Api.Chat;

public static class ChatExtensions
{
    public static IHostApplicationBuilder AddChat(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<PassageSearch>();
        builder.Services.AddScoped<AnswerCompletion>();
        builder.Services.AddScoped<AnswerStream>();

        return builder;
    }
}
