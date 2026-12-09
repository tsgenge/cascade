namespace CascadeEsdm.SharedKernel.Infrastructure.Storage;

/// <summary>
///     Provides batches of event-stream documents to a registered handler. Implementations
///     are expected to guarantee at-least-once delivery: if the handler throws, the batch
///     is redelivered rather than skipped.
/// </summary>
/// <typeparam name="TDocument">The document type yielded by the feed.</typeparam>
public interface IEventStreamFeed<TDocument>
    where TDocument : class, IDocument
{
    Task StartAsync(Func<IReadOnlyList<TDocument>, CancellationToken, Task> handler,
        CancellationToken cancellationToken);

    Task StopAsync(CancellationToken cancellationToken);
}
