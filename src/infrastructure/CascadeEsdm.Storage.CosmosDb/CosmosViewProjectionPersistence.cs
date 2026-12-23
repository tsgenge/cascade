using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace CascadeEsdm.Storage.CosmosDb;

internal sealed class CosmosViewProjectionPersistence<TView> : IViewProjectionPersistence<TView>
    where TView : IView
{
    private const string RruKey = "TotalCosmosDbRequestCharge = {0}";
    private const int ProjectionPageSize = 1000;
    private const int TransactionalBatchLimit = 100;
    private readonly Container _container;
    private readonly ILogger<CosmosViewProjectionPersistence<TView>> _logger;

    public CosmosViewProjectionPersistence(CosmosClient client, IOptions<CosmosOptions> cosmosOptions,
        IEnumerable<IViewContainerDefinition> viewContainerDefinitions,
        ILogger<CosmosViewProjectionPersistence<TView>> logger)
    {
        if (client == null)
            throw new ArgumentNullException(nameof(client));
        if (cosmosOptions == null)
            throw new ArgumentNullException(nameof(cosmosOptions));

        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        var definitions = viewContainerDefinitions?.ToArray() ?? [];
        if (definitions.Length != 1)
            throw new InvalidOperationException("Cosmos projection persistence requires exactly one view container definition.");

        _container = client.GetDatabase(cosmosOptions.Value.DatabaseName).GetContainer(definitions[0].Name);
    }

    public async Task<IReadOnlyList<TView>> GetRowsAsync(ProjectionRowQuery query, CancellationToken token = default)
    {
        var documents = await QueryDocumentsAsync(query, token);
        return documents.Where(document => document.View != null)
            .Select(document => document.View!)
            .ToArray();
    }

    public async Task<IReadOnlyList<TView>> DeleteRowsAsync(ProjectionRowQuery query, CancellationToken token = default)
    {
        var documents = await QueryDocumentsAsync(query, token);
        foreach (var document in documents) {
            try {
                var response = await _container.DeleteItemAsync<CosmosViewDocument<TView>>(
                    document.Id.ToString(), new PartitionKey(document.PartitionKey), cancellationToken: token);
                _logger.LogInformation(RruKey, response.RequestCharge);
            }
            catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound) {
            }
        }

        return documents.Where(document => document.View != null)
            .Select(document => document.View!)
            .ToArray();
    }

    public async Task SaveRowsAsync(IReadOnlyList<TView> rows, ProjectionWriteContext context,
        CancellationToken token = default)
    {
        if (rows.Count == 0)
            return;

        var documents = new List<CosmosViewDocument<TView>>();
        foreach (var row in rows) {
            var existing = await ReadDocumentAsync(row.Id, context.Scope.Value, token);
            if (existing != null) {
                existing.View = row;
                if (!existing.Sources.Contains(context.Subject, StringComparer.Ordinal))
                    existing.Sources.Add(context.Subject);
                documents.Add(existing);
                continue;
            }

            documents.Add(new CosmosViewDocument<TView>
            {
                Id = row.Id,
                PartitionKey = context.Scope.Value,
                Created = DateTime.UtcNow,
                View = row,
                Type = context.ViewName,
                Sources = [context.Subject]
            });
        }

        var position = 0;
        while (position < documents.Count) {
            var batch = _container.CreateTransactionalBatch(new PartitionKey(context.Scope.Value));
            var batchCount = 0;
            while (position < documents.Count && batchCount < TransactionalBatchLimit) {
                batch.UpsertItem(documents[position]);
                position++;
                batchCount++;
            }

            var response = await batch.ExecuteAsync(token);
            _logger.LogInformation(RruKey, response.RequestCharge);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(
                    $"Cosmos projection batch failed with status {(int)response.StatusCode}: {response.ErrorMessage}");
        }
    }

    private async Task<IReadOnlyList<CosmosViewDocument<TView>>> QueryDocumentsAsync(ProjectionRowQuery query,
        CancellationToken token)
    {
        var parameters = new List<CosmosQueryValue>
        {
            new("@__type", query.ViewName),
            new("@__scope", query.Scope.Value)
        };
        var selection = CosmosQueryTranslator.TranslateProjectionSelection(query.Selection, parameters);
        var definition = new QueryDefinition(
            $"SELECT * FROM c WHERE {CosmosQueryTranslator.CreateBaseWhere()} AND ({selection})");
        foreach (var parameter in parameters) {
            definition.WithParameter(parameter.Name, parameter.Value);
        }

        var documents = new List<CosmosViewDocument<TView>>();
        using var iterator = _container.GetItemQueryIterator<CosmosViewDocument<TView>>(
            definition,
            null,
            new QueryRequestOptions
            {
                MaxItemCount = ProjectionPageSize,
                PartitionKey = new PartitionKey(query.Scope.Value)
            });

        while (iterator.HasMoreResults) {
            var response = await iterator.ReadNextAsync(token);
            _logger.LogInformation(RruKey, response.RequestCharge);
            documents.AddRange(response);
        }

        return documents;
    }

    private async Task<CosmosViewDocument<TView>?> ReadDocumentAsync(Guid id, string scope, CancellationToken token)
    {
        try {
            var response = await _container.ReadItemAsync<CosmosViewDocument<TView>>(
                id.ToString(), new PartitionKey(scope), cancellationToken: token);
            _logger.LogInformation(RruKey, response.RequestCharge);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound) {
            return null;
        }
    }
}
