using System.Data.Common;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ragtime.Api.Data;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

/// <summary>A transient error around a commit makes the whole transaction run again.</summary>
public sealed class SqlRetryTests(SqlServerFixture sqlServer) : IAsyncLifetime
{
    private readonly RagtimeApplication _application = new(sqlServer);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_upload_is_stored_once(bool afterCommit)
    {
        var fault = new CommitFault(afterCommit);
        await using var application = WithFault(fault);
        using var visitor = application.CreateClient();
        fault.Arm();

        await visitor.UploadDocumentAsync("once.txt", "Cats purr.");
        await visitor.WaitForDocumentAsync("once.txt");

        Assert.True(fault.HasFired);
        Assert.Single(await visitor.ListDocumentsAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Ingested_chunks_are_stored_once(bool afterCommit)
    {
        var fault = new CommitFault(afterCommit);
        var generator = new RecordingEmbeddingGenerator();
        using var errors = new ErrorLog();
        await using var application = WithFault(fault, generator).WithWebHostBuilder(
            builder => builder.ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(errors)));
        using var visitor = application.CreateClient();
        var uploaded = await visitor.UploadDocumentAsync("once.txt", "Cats purr.");
        await generator.Started.Task.WaitAsync(TestContext.Current.CancellationToken);
        // The upload has committed, so the next commit is the one that stores the chunks.
        fault.Arm();

        generator.Gate.SetResult();
        await visitor.WaitForDocumentAsync("once.txt");
        await DocumentApi.EventuallyAsync(() => Task.FromResult(fault.HasFired));
        // A second document shows that the worker has finished with the first one, retry included.
        await visitor.UploadDocumentAsync("after.txt", "Dogs bark.");
        await visitor.WaitForDocumentAsync("after.txt");

        await using var scope = application.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<RagtimeDbContext>();
        var chunk = await database.Chunks.SingleAsync(
            candidate => candidate.DocumentId == uploaded.Id,
            TestContext.Current.CancellationToken);
        Assert.Equal("Cats purr.", chunk.Text);
        Assert.Empty(errors.Messages);
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> WithFault(
        CommitFault fault,
        RecordingEmbeddingGenerator? generator = null) =>
        _application.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.ConfigureDbContext<RagtimeDbContext>(options => options.AddInterceptors(fault));
            if (generator is not null)
            {
                services.AddSingleton<Microsoft.Extensions.AI.IEmbeddingGenerator<
                    string, Microsoft.Extensions.AI.Embedding<float>>>(generator);
            }
        }));

    /// <summary>Fails one commit with an error that EF retries, either before or after it reached the database.</summary>
    private sealed class CommitFault(bool afterCommit) : DbTransactionInterceptor
    {
        private int _armed;

        public bool HasFired { get; private set; }

        public void Arm() => Interlocked.Exchange(ref _armed, 1);

        public override ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            if (!afterCommit) FireIfArmed();

            return ValueTask.FromResult(result);
        }

        public override Task TransactionCommittedAsync(
            DbTransaction transaction,
            TransactionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            if (afterCommit) FireIfArmed();

            return Task.CompletedTask;
        }

        private void FireIfArmed()
        {
            if (Interlocked.Exchange(ref _armed, 0) == 0) return;

            HasFired = true;
            throw new TimeoutException("A transient fault from the test.");
        }
    }
}
