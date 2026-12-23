using System.Text.Json;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Views;
using Microsoft.Data.SqlClient;

namespace CascadeEsdm.Storage.SqlServer;

internal sealed class SqlServerViewProjectionPersistence<TView> : IViewProjectionPersistence<TView>
    where TView : IView
{
    private readonly SqlServerSchemaInitializer _schemaInitializer;

    public SqlServerViewProjectionPersistence(SqlServerSchemaInitializer schemaInitializer)
    {
        _schemaInitializer = schemaInitializer ?? throw new ArgumentNullException(nameof(schemaInitializer));
    }

    public async Task<IReadOnlyList<TView>> GetRowsAsync(ProjectionRowQuery query, CancellationToken token = default)
    {
        await _schemaInitializer.EnsureInitializedAsync(token);
        var sql = CreateSelectionQuery(query, delete: false);

        using var connection = _schemaInitializer.CreateConnection();
        await connection.OpenAsync(token);
        using var command = SqlServerQueryStorage<TView>.CreateCommand(connection, sql);
        return await ReadPayloadsAsync(command, token);
    }

    public async Task<IReadOnlyList<TView>> DeleteRowsAsync(ProjectionRowQuery query, CancellationToken token = default)
    {
        await _schemaInitializer.EnsureInitializedAsync(token);
        var sql = CreateSelectionQuery(query, delete: true);

        using var connection = _schemaInitializer.CreateConnection();
        await connection.OpenAsync(token);
        using var command = SqlServerQueryStorage<TView>.CreateCommand(connection, sql);
        return await ReadPayloadsAsync(command, token);
    }

    public async Task SaveRowsAsync(IReadOnlyList<TView> rows, ProjectionWriteContext context,
        CancellationToken token = default)
    {
        if (rows.Count == 0)
            return;

        await _schemaInitializer.EnsureInitializedAsync(token);
        using var connection = _schemaInitializer.CreateConnection();
        await connection.OpenAsync(token);
        using var transaction = connection.BeginTransaction();

        try {
            foreach (var row in rows) {
                var sources = await GetExistingSourcesAsync(connection, transaction, row.Id, context, token);
                if (!sources.Contains(context.Subject, StringComparer.Ordinal))
                    sources.Add(context.Subject);

                await UpsertRowAsync(connection, transaction, row, context, sources, token);
            }

            transaction.Commit();
        }
        catch {
            transaction.Rollback();
            throw;
        }
    }

    private static ParameterisedSql CreateSelectionQuery(ProjectionRowQuery query, bool delete)
    {
        var parameters = new List<SqlQueryParameter>
        {
            new("@__modelType", SqlServerModelNames.GetModelTypeName(query.ViewType)),
            new("@__scope", query.Scope.Value)
        };
        var selection = SqlServerQueryTranslator.TranslateProjectionSelection(query.Selection, parameters);
        var where = $"{SqlServerQueryTranslator.CreateBaseWhere()} AND ({selection})";
        var sql = delete
            ? $"DELETE FROM {SqlServerSchemaInitializer.QualifiedTableName} OUTPUT DELETED.[Payload] WHERE {where}"
            : $"SELECT [Payload] FROM {SqlServerSchemaInitializer.QualifiedTableName} WHERE {where}";
        return new ParameterisedSql(sql, parameters);
    }

    private static async Task<IReadOnlyList<TView>> ReadPayloadsAsync(SqlCommand command, CancellationToken token)
    {
        var rows = new List<TView>();
        using var reader = await command.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token)) {
            var payload = reader.GetString(0);
            var row = JsonSerializer.Deserialize<TView>(payload, SqlServerJson.Options);
            if (row != null)
                rows.Add(row);
        }

        return rows;
    }

    private async Task<List<string>> GetExistingSourcesAsync(SqlConnection connection, SqlTransaction transaction,
        Guid rowKey, ProjectionWriteContext context, CancellationToken token)
    {
        const string sql = "SELECT [Sources] FROM [cascade_read].[ReadModels] " +
                           "WHERE [ModelType] = @__modelType AND [Scope] = @__scope AND [RowKey] = @__key";
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@__modelType", SqlServerModelNames.GetModelTypeName(context.ViewType));
        command.Parameters.AddWithValue("@__scope", context.Scope.Value);
        command.Parameters.AddWithValue("@__key", rowKey);
        var json = await command.ExecuteScalarAsync(token) as string;
        if (string.IsNullOrWhiteSpace(json))
            return [];

        return JsonSerializer.Deserialize<List<string>>(json, SqlServerJson.Options) ?? [];
    }

    private static async Task UpsertRowAsync(SqlConnection connection, SqlTransaction transaction, TView row,
        ProjectionWriteContext context, List<string> sources, CancellationToken token)
    {
        const string sql = """
MERGE [cascade_read].[ReadModels] WITH (HOLDLOCK) AS target
USING (SELECT @__modelType AS [ModelType], @__scope AS [Scope], @__key AS [RowKey]) AS source
ON target.[ModelType] = source.[ModelType]
   AND target.[Scope] = source.[Scope]
   AND target.[RowKey] = source.[RowKey]
WHEN MATCHED THEN
    UPDATE SET [Payload] = @__payload,
               [Sources] = @__sources,
               [Modified] = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT ([ModelType], [Scope], [RowKey], [Payload], [Sources])
    VALUES (@__modelType, @__scope, @__key, @__payload, @__sources);
""";
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@__modelType", SqlServerModelNames.GetModelTypeName(context.ViewType));
        command.Parameters.AddWithValue("@__scope", context.Scope.Value);
        command.Parameters.AddWithValue("@__key", row.Id);
        command.Parameters.AddWithValue("@__payload", JsonSerializer.Serialize(row, SqlServerJson.Options));
        command.Parameters.AddWithValue("@__sources", JsonSerializer.Serialize(sources, SqlServerJson.Options));
        await command.ExecuteNonQueryAsync(token);
    }
}
