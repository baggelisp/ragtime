using Microsoft.Data.SqlClient;
using Ragtime.IntegrationTests.Infrastructure;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(SqlServerFixture))]

namespace Ragtime.IntegrationTests.Infrastructure;

/// <summary>
/// One real SQL Server for the whole run: a throwaway container, or the server in TEST_SQL_CONNECTION. Every
/// application under test gets a database of its own.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private const string ConnectionVariable = "TEST_SQL_CONNECTION";
    private const string Image = "mcr.microsoft.com/mssql/server:2025-latest";
    private readonly string? _externalConnection = Environment.GetEnvironmentVariable(ConnectionVariable);
    private MsSqlContainer? _container;

    public async ValueTask InitializeAsync()
    {
        if (!string.IsNullOrWhiteSpace(_externalConnection)) return;

        _container = new MsSqlBuilder(Image).Build();
        await _container.StartAsync(TestContext.Current.CancellationToken);
    }

    public string CreateConnectionString(string databaseName) =>
        new SqlConnectionStringBuilder(ServerConnection) { InitialCatalog = databaseName }.ConnectionString;

    public async ValueTask DisposeAsync()
    {
        if (_container is not null) await _container.DisposeAsync();
    }

    private string ServerConnection => _container?.GetConnectionString()
        ?? _externalConnection
        ?? throw new InvalidOperationException("The SQL Server fixture has not started.");
}
