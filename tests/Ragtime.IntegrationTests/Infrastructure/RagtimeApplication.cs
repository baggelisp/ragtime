using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Ragtime.Api.Ai;
using Ragtime.Api.Data;
using Ragtime.Api.Documents;

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>
/// The real API on a real database. Only the models and the clock are fakes. Each call to
/// <see cref="WebApplicationFactory{TEntryPoint}.CreateClient()"/> is a new visitor with its own cookies.
/// </summary>
public sealed class RagtimeApplication(
    SqlServerFixture sqlServer,
    IReadOnlyDictionary<string, string?>? settings = null) : WebApplicationFactory<Program>
{
    private static readonly TimeSpan SeedingPatience = TimeSpan.FromSeconds(30);
    private readonly string _databaseName = $"ragtime_{Guid.NewGuid():N}";

    public FakeChatClient ChatClient { get; } = new();

    public FakeEmbeddingGenerator EmbeddingGenerator { get; } = new();

    public FakeToolSupport ToolSupport { get; } = new();

    public FakeTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);

    public async Task<TResult> QueryDatabaseAsync<TResult>(Func<RagtimeDbContext, Task<TResult>> query)
    {
        await using var scope = Services.CreateAsyncScope();

        return await query(scope.ServiceProvider.GetRequiredService<RagtimeDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("ConnectionStrings:ragtime", sqlServer.CreateConnectionString(_databaseName));

        foreach (var (key, value) in settings ?? new Dictionary<string, string?>()) builder.UseSetting(key, value);

        builder.ConfigureTestServices(services =>
        {
            services.Remove(services.Single(
                service => service.ImplementationType == typeof(OllamaModelProvisioner)));
            services.AddHostedService<HostedModelReadiness>();
            services.AddSingleton<IChatClient>(ChatClient);
            services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(EmbeddingGenerator);
            services.AddSingleton<TimeProvider>(Time);
            services.AddSingleton<IToolSupport>(ToolSupport);
        });
    }

    /// <summary>
    /// Returns once the samples are seeded. Seeding removes samples without a file, so a test that stores a sample
    /// straight into the database has to come after it.
    /// </summary>
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        host.Services.GetRequiredService<SampleSeedingSignal>().Completed.Wait(SeedingPatience);

        return host;
    }

    public override async ValueTask DisposeAsync()
    {
        // The background services must stop first: they would still be using the database that is dropped here.
        await base.DisposeAsync();

        var options = new DbContextOptionsBuilder<RagtimeDbContext>()
            .UseSqlServer(sqlServer.CreateConnectionString(_databaseName))
            .Options;
        await using var database = new RagtimeDbContext(options);
        await database.Database.EnsureDeletedAsync();
    }
}
