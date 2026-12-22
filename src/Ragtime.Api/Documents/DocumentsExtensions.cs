using Microsoft.Extensions.Options;

namespace Ragtime.Api.Documents;

public static class DocumentsExtensions
{
    public static IHostApplicationBuilder AddDocuments(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<DocumentsOptions>()
            .BindConfiguration(DocumentsOptions.SectionName)
            .ValidateDataAnnotations()
            .Validate(
                options => options.OverlapTokens < options.ChunkTokens,
                $"{DocumentsOptions.SectionName}:{nameof(DocumentsOptions.OverlapTokens)} must be smaller than "
                + $"{DocumentsOptions.SectionName}:{nameof(DocumentsOptions.ChunkTokens)}.")
            .ValidateOnStart();

        builder.Services.AddSingleton(provider =>
        {
            var options = provider.GetRequiredService<IOptions<DocumentsOptions>>().Value;

            return new TextChunker(options.ChunkTokens, options.OverlapTokens);
        });
        builder.Services.AddSingleton<IsolatedTextExtractor>();
        builder.Services.AddSingleton<IngestionQueue>();
        builder.Services.AddSingleton<SampleSeedingSignal>();
        builder.Services.AddScoped<DocumentUploader>();
        builder.Services.AddScoped<DocumentIngestor>();
        builder.Services.AddScoped<SampleSeeder>();
        builder.Services.AddHostedService<IngestionWorker>();
        builder.Services.AddHostedService<ExpiredDocumentCleanup>();

        return builder;
    }
}
