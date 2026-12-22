using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.SharedKernel.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.Storage.SqlServer;

public sealed class SqlServerStorageBuilder
{
    private readonly InfrastructureBuilder _infrastructureBuilder;
    private string _connectionString = string.Empty;

    internal SqlServerStorageBuilder(InfrastructureBuilder infrastructureBuilder)
    {
        _infrastructureBuilder = infrastructureBuilder ?? throw new ArgumentNullException(nameof(infrastructureBuilder));
    }

    public SqlServerStorageBuilder WithConnectionString(string connectionString)
    {
        _connectionString = connectionString;
        return this;
    }

    internal void Build()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
            throw new InvalidOperationException("SQL Server connection string is required, use WithConnectionString().");

        _infrastructureBuilder.Services.AddSingleton(new SqlServerOptions { ConnectionString = _connectionString });
        _infrastructureBuilder.Services.AddSingleton<SqlServerSchemaInitializer>();
        _infrastructureBuilder.Services.AddGeneric(typeof(IQueryStorage<>), typeof(SqlServerQueryStorage<>));
        _infrastructureBuilder.Services.AddGeneric(typeof(IViewProjectionPersistence<>), typeof(SqlServerViewProjectionPersistence<>));
    }
}
