using System.Text.Json;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using Microsoft.Data.SqlClient;

namespace CascadeEsdm.Storage.SqlServer;

internal sealed class SqlServerQueryStorage<TStorageModel> : IQueryStorage<TStorageModel>
{
    private readonly SqlServerSchemaInitializer _schemaInitializer;

    public SqlServerQueryStorage(SqlServerSchemaInitializer schemaInitializer)
    {
        _schemaInitializer = schemaInitializer ?? throw new ArgumentNullException(nameof(schemaInitializer));
    }

    public QueryStorageCapabilities Capabilities { get; } = new(false, true);

    public async Task<TStorageModel?> GetSingleAsync(CompiledQuery query, Guid key, ViewScope scope,
        CancellationToken token = default)
    {
        await _schemaInitializer.EnsureInitializedAsync(token);
        var sql = SqlServerQueryTranslator.CreateSingle(query, key, scope);

        using var connection = _schemaInitializer.CreateConnection();
        await connection.OpenAsync(token);
        using var command = CreateCommand(connection, sql);
        var payload = await command.ExecuteScalarAsync(token) as string;
        return payload == null ? default : JsonSerializer.Deserialize<TStorageModel>(payload, SqlServerJson.Options);
    }

    public Task<ContinuousStoragePage<TStorageModel>> GetContinuousPageAsync(CompiledQuery query, ViewScope scope,
        ContinuousQueryPageRequest page, CancellationToken token = default)
    {
        throw new QueryCapabilityException("SQL Server query storage does not support continuous paging.");
    }

    public async Task<IndexedStoragePage<TStorageModel>> GetIndexedPageAsync(CompiledQuery query, ViewScope scope,
        IndexedQueryPageRequest page, CancellationToken token = default)
    {
        await _schemaInitializer.EnsureInitializedAsync(token);
        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, scope, page, out var countSql);

        using var connection = _schemaInitializer.CreateConnection();
        await connection.OpenAsync(token);

        using var countCommand = CreateCommand(connection, countSql);
        var totalCount = checked((int)Convert.ToInt64(await countCommand.ExecuteScalarAsync(token)));

        var items = new List<TStorageModel>();
        using var pageCommand = CreateCommand(connection, sql);
        using var reader = await pageCommand.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token)) {
            var payload = reader.GetString(0);
            var item = JsonSerializer.Deserialize<TStorageModel>(payload, SqlServerJson.Options);
            if (item != null)
                items.Add(item);
        }

        return new IndexedStoragePage<TStorageModel>(items, totalCount);
    }

    internal static SqlCommand CreateCommand(SqlConnection connection, ParameterisedSql sql,
        SqlTransaction? transaction = null)
    {
        var command = new SqlCommand(sql.Text, connection, transaction);
        foreach (var parameter in sql.Parameters) {
            if (!parameter.DbType.HasValue) {
                command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
                continue;
            }

            var sqlParameter = command.Parameters.Add(parameter.Name, parameter.DbType.Value);
            if (parameter.Precision.HasValue)
                sqlParameter.Precision = parameter.Precision.Value;
            if (parameter.Scale.HasValue)
                sqlParameter.Scale = parameter.Scale.Value;
            sqlParameter.Value = parameter.Value ?? DBNull.Value;
        }

        return command;
    }
}
