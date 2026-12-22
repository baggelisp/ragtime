using Microsoft.EntityFrameworkCore;
using Ragtime.IntegrationTests.Infrastructure;

namespace Ragtime.IntegrationTests.Documents;

internal static class Restart
{
    private const string ConnectionSetting = "ConnectionStrings:ragtime";

    /// <summary>A second application on the same database, as after a restart.</summary>
    public static async Task<RagtimeApplication> RestartAsync(
        this RagtimeApplication application,
        SqlServerFixture sqlServer,
        params (string Key, string Value)[] settings)
    {
        var databaseName = await application.QueryDatabaseAsync(
            database => Task.FromResult(database.Database.GetDbConnection().Database));

        return new RagtimeApplication(sqlServer, settings
            .ToDictionary(setting => setting.Key, setting => (string?)setting.Value)
            .Append(new(ConnectionSetting, sqlServer.CreateConnectionString(databaseName)))
            .ToDictionary());
    }
}
