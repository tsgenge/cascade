using CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;

public sealed class SqlServer2025ContainerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest")
        .WithDatabase("cascade")
        .Build();

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();

        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using (var command = new SqlCommand("ALTER DATABASE [cascade] SET COMPATIBILITY_LEVEL = 170", connection)) {
            await command.ExecuteNonQueryAsync();
        }

        await ProjectionSeedHarness.SeedSqlServerAsync(ConnectionString);
    }

    public async Task DisposeAsync()
    {
        await _container.DisposeAsync();
    }
}
