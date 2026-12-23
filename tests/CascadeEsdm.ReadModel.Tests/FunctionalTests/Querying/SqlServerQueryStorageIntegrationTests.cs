using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.Storage.SqlServer;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

public class SqlServerQueryStorageIntegrationTests : ProviderQueryConformanceTests,
    IClassFixture<SqlServer2025ContainerFixture>
{
    private readonly SqlServer2025ContainerFixture _fixture;

    public SqlServerQueryStorageIntegrationTests(SqlServer2025ContainerFixture fixture)
    {
        _fixture = fixture;
    }

    protected override Task<IQueryStorage<ProviderConformanceView>> CreateStorageAsync()
    {
        var initializer = new SqlServerSchemaInitializer(new SqlServerOptions { ConnectionString = _fixture.ConnectionString });
        return Task.FromResult<IQueryStorage<ProviderConformanceView>>(
            new SqlServerQueryStorage<ProviderConformanceView>(initializer));
    }
}
