using CascadeEsdm.ReadModel.Querying;
using Microsoft.Data.SqlClient;

namespace CascadeEsdm.Storage.SqlServer;

internal sealed class SqlServerSchemaInitializer
{
    internal const string SchemaName = "cascade_read";
    internal const string TableName = "ReadModels";
    internal const string QualifiedTableName = "[cascade_read].[ReadModels]";

    private readonly SqlServerOptions _options;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private bool _initialized;

    public SqlServerSchemaInitializer(SqlServerOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task EnsureInitializedAsync(CancellationToken token = default)
    {
        if (_initialized)
            return;

        await _initializationLock.WaitAsync(token);
        try {
            if (_initialized)
                return;

            await using var connection = new SqlConnection(_options.ConnectionString);
            await connection.OpenAsync(token);
            await EnsureCompatibilityLevelAsync(connection, token);
            await EnsureSchemaAsync(connection, token);
            _initialized = true;
        }
        finally {
            _initializationLock.Release();
        }
    }

    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_options.ConnectionString);
    }

    private static async Task EnsureCompatibilityLevelAsync(SqlConnection connection, CancellationToken token)
    {
        await using var command = new SqlCommand(
            "SELECT compatibility_level FROM sys.databases WHERE name = DB_NAME()", connection);
        var result = await command.ExecuteScalarAsync(token);
        var compatibilityLevel = Convert.ToInt32(result);
        if (compatibilityLevel < 170)
            throw new QueryCapabilityException(
                $"SQL Server read-model querying requires database compatibility level 170 or higher; the current database uses {compatibilityLevel}.");
    }

    private static async Task EnsureSchemaAsync(SqlConnection connection, CancellationToken token)
    {
        const string sql = """
IF SCHEMA_ID(N'cascade_read') IS NULL
    EXEC(N'CREATE SCHEMA [cascade_read]');

IF OBJECT_ID(N'[cascade_read].[ReadModels]', N'U') IS NULL
BEGIN
    CREATE TABLE [cascade_read].[ReadModels]
    (
        [ModelType] nvarchar(450) NOT NULL,
        [Scope] nvarchar(450) NOT NULL,
        [RowKey] uniqueidentifier NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [Sources] nvarchar(max) NOT NULL CONSTRAINT [DF_ReadModels_Sources] DEFAULT (N'[]'),
        [Created] datetimeoffset NOT NULL CONSTRAINT [DF_ReadModels_Created] DEFAULT (SYSUTCDATETIME()),
        [Modified] datetimeoffset NOT NULL CONSTRAINT [DF_ReadModels_Modified] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ReadModels] PRIMARY KEY CLUSTERED ([ModelType], [Scope], [RowKey])
    );
END
""";
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(token);
    }
}
