namespace Ragtime.Api.Agent;

public static class AgentExtensions
{
    public static IHostApplicationBuilder AddAgent(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<AgentOptions>()
            .BindConfiguration(AgentOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<AgentTurnLimiter>();
        builder.Services.AddScoped<DocumentSummarizer>();
        builder.Services.AddScoped<AgentTools>();
        builder.Services.AddScoped<AgentStream>();
        builder.Services.AddScoped<AgentStarter>();

        return builder;
    }
}
