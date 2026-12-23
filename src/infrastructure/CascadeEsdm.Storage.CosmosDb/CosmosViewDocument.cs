using CascadeEsdm.ReadModel.Views;
using System.Text.Json.Serialization;

namespace CascadeEsdm.Storage.CosmosDb;

internal sealed class CosmosViewDocument<TView>
    where TView : IView
{
    [JsonPropertyName("id")]
    public Guid Id { get; set; }
    [JsonPropertyName("partitionKey")]
    public string PartitionKey { get; set; } = string.Empty;
    [JsonPropertyName("view")]
    public TView? View { get; set; }
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    [JsonPropertyName("created")]
    public DateTimeOffset Created { get; set; }
    [JsonPropertyName("sources")]
    public List<string> Sources { get; set; } = new();
    [JsonPropertyName("groups")]
    public List<Guid> Groups { get; set; } = new();
    [JsonPropertyName("_etag")]
    public string ETag { get; set; } = "*";
    [JsonPropertyName("_ts")]
    public long? Timestamp { get; set; }
}
