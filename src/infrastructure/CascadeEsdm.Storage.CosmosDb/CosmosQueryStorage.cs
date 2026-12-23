using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CascadeEsdm.Storage.CosmosDb;

internal sealed class CosmosQueryStorage<TStorageModel> : IQueryStorage<TStorageModel>
{
    private const string RruKey = "TotalCosmosDbRequestCharge = {0}";
    private static readonly JsonSerializerOptions ViewSerializerOptions = DefaultSerialisationSettings.UsingTypeQualifiedName();
    private readonly Container _container;
    private readonly ILogger<CosmosQueryStorage<TStorageModel>> _logger;

    public CosmosQueryStorage(CosmosClient client, IOptions<CosmosOptions> cosmosOptions,
        IEnumerable<IViewContainerDefinition> viewContainerDefinitions,
        ILogger<CosmosQueryStorage<TStorageModel>> logger)
    {
        if (client == null)
            throw new ArgumentNullException(nameof(client));
        if (cosmosOptions == null)
            throw new ArgumentNullException(nameof(cosmosOptions));

        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        var definitions = viewContainerDefinitions?.ToArray() ?? [];
        if (definitions.Length != 1)
            throw new InvalidOperationException("Cosmos query storage requires exactly one view container definition.");

        _container = client.GetDatabase(cosmosOptions.Value.DatabaseName).GetContainer(definitions[0].Name);
    }

    public QueryStorageCapabilities Capabilities { get; } = new(true, false);

    public async Task<TStorageModel?> GetSingleAsync(CompiledQuery query, Guid key, ViewScope scope,
        CancellationToken token = default)
    {
        if (string.Equals(query.KeyPropertyPath, "Id", StringComparison.Ordinal)) {
            try {
                var response = await _container.ReadItemAsync<CosmosStoredViewDocument>(
                    key.ToString(), new PartitionKey(scope.Value), cancellationToken: token);
                _logger.LogInformation(RruKey, response.RequestCharge);
                if (!string.Equals(response.Resource.Type, query.ModelType.Name, StringComparison.Ordinal))
                    return default;

                return DeserializeView(response.Resource.View);
            }
            catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound) {
                if (await ContainerExistsAsync(token))
                    return default;

                throw;
            }
        }

        var translated = CosmosQueryTranslator.CreateSingle(query, key, scope);
        var definition = CreateQueryDefinition(translated);
        using var iterator = _container.GetItemQueryIterator<CosmosStoredViewDocument>(
            definition,
            null,
            new QueryRequestOptions
            {
                MaxItemCount = 1,
                PartitionKey = new PartitionKey(scope.Value)
            });

        if (!iterator.HasMoreResults)
            return default;

        var responsePage = await iterator.ReadNextAsync(token);
        _logger.LogInformation(RruKey, responsePage.RequestCharge);
        return responsePage.Select(document => DeserializeView(document.View)).FirstOrDefault();
    }

    public async Task<ContinuousStoragePage<TStorageModel>> GetContinuousPageAsync(CompiledQuery query, ViewScope scope,
        ContinuousQueryPageRequest page, CancellationToken token = default)
    {
        var translated = CosmosQueryTranslator.CreateContinuousPage(query, scope);
        var definition = CreateQueryDefinition(translated);

        FeedResponse<CosmosStoredViewDocument> response;
        try {
            using var iterator = _container.GetItemQueryIterator<CosmosStoredViewDocument>(
                definition,
                page.ContinuationToken,
                new QueryRequestOptions
                {
                    MaxItemCount = page.PageSize,
                    PartitionKey = new PartitionKey(scope.Value)
                });

            if (!iterator.HasMoreResults)
                return new ContinuousStoragePage<TStorageModel>([], null);

            response = await iterator.ReadNextAsync(token);
        }
        catch (CosmosException ex) when (!string.IsNullOrWhiteSpace(page.ContinuationToken) &&
                                         ex.StatusCode == HttpStatusCode.BadRequest) {
            throw new QueryValidationException("The supplied continuation token is not valid for Cosmos query storage.", ex);
        }
        catch (ArgumentException ex) when (!string.IsNullOrWhiteSpace(page.ContinuationToken)) {
            throw new QueryValidationException("The supplied continuation token is not valid for Cosmos query storage.", ex);
        }

        _logger.LogInformation(RruKey, response.RequestCharge);
        var items = response
            .Select(document => DeserializeView(document.View))
            .Where(item => item != null)
            .Cast<TStorageModel>()
            .ToArray();

        return new ContinuousStoragePage<TStorageModel>(items,
            string.IsNullOrWhiteSpace(response.ContinuationToken) ? null : response.ContinuationToken);
    }

    public Task<IndexedStoragePage<TStorageModel>> GetIndexedPageAsync(CompiledQuery query, ViewScope scope,
        IndexedQueryPageRequest page, CancellationToken token = default)
    {
        throw new QueryCapabilityException("Cosmos query storage does not support indexed paging.");
    }

    private async Task<bool> ContainerExistsAsync(CancellationToken token)
    {
        try {
            await _container.ReadContainerAsync(cancellationToken: token);
            return true;
        }
        catch (CosmosException ex) when (ex.StatusCode == HttpStatusCode.NotFound) {
            return false;
        }
    }

    private static QueryDefinition CreateQueryDefinition(CosmosParameterisedQuery query)
    {
        var definition = new QueryDefinition(query.Text);
        foreach (var parameter in query.Parameters) {
            definition.WithParameter(parameter.Name, parameter.Value);
        }

        return definition;
    }

    private static TStorageModel? DeserializeView(JsonElement view)
    {
        if (view.ValueKind == JsonValueKind.Undefined || view.ValueKind == JsonValueKind.Null)
            return default;

        return JsonSerializer.Deserialize<TStorageModel>(view.GetRawText(), ViewSerializerOptions);
    }

    private sealed class CosmosStoredViewDocument
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
        [JsonPropertyName("partitionKey")]
        public string PartitionKey { get; set; } = string.Empty;
        [JsonPropertyName("view")]
        public JsonElement View { get; set; }
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;
    }
}
