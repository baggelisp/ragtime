namespace Ragtime.Api.Collections;

public static class CollectionsExtensions
{
    public static IHostApplicationBuilder AddCollections(this IHostApplicationBuilder builder)
    {
        builder.Services.AddScoped<CollectionStore>();

        return builder;
    }
}
