using CascadeEsdm.Contracts.Events;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CascadeEsdm.WriteModel.EventStream;

internal class EventStreamPublisher : IHostedService
{
    private static readonly EventId FeedStartedEventId = new(7000, "EventStreamFeedStarted");

    private static readonly Action<ILogger, Exception?> FeedStartedLog = LoggerMessage.Define(
        LogLevel.Information,
        FeedStartedEventId,
        "Event stream feed reader started.");

    private readonly IEventStreamFeed<EventDocument> _feed;
    private readonly IMessageSender _sender;
    private readonly JsonSerializerOptions _serializerOptions;
    private readonly Func<EventEnvelope, string> _topicResolver;
    private readonly Func<EventEnvelope, string?> _sessionIdProvider;
    private readonly ILogger<EventStreamPublisher> _logger;

    public EventStreamPublisher(IEventStreamFeed<EventDocument> feed, IMessageSender sender,
        JsonSerializerOptions serializerOptions, Func<EventEnvelope, string> topicResolver,
        Func<EventEnvelope, string?> sessionIdProvider, ILogger<EventStreamPublisher> logger)
    {
        _feed = feed ?? throw new ArgumentNullException(nameof(feed));
        _sender = sender ?? throw new ArgumentNullException(nameof(sender));
        _serializerOptions = serializerOptions ?? throw new ArgumentNullException(nameof(serializerOptions));
        _topicResolver = topicResolver ?? throw new ArgumentNullException(nameof(topicResolver));
        _sessionIdProvider = sessionIdProvider ?? throw new ArgumentNullException(nameof(sessionIdProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        FeedStartedLog(_logger, null);
        return _feed.StartAsync(HandleBatchAsync, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return _feed.StopAsync(cancellationToken);
    }

    private async Task HandleBatchAsync(IReadOnlyList<EventDocument> documents,
        CancellationToken cancellationToken)
    {
        if (documents.Count == 0)
            return;

        var pending = new List<PendingMessage>(documents.Count);
        foreach (var document in documents) {
            var envelope = document.Envelope;
            var body = JsonSerializer.Serialize(envelope, _serializerOptions);
            var message = new Message(body, new Dictionary<string, object>());
            var topic = _topicResolver(envelope);
            var sessionValue = _sessionIdProvider(envelope);
            var options = string.IsNullOrEmpty(sessionValue)
                ? null
                : new MessageOptions(new SessionId(sessionValue));
            pending.Add(new PendingMessage(topic, message, options));
        }

        var enqueued = 0;
        foreach (var group in pending.GroupBy(p => p.Topic)) {
            var optionsByBody = group.ToDictionary(p => p.Message.Body, p => p.Options);
            await _sender.SendBatchAsync(group.Key, group.Select(p => p.Message),
                message => optionsByBody[message.Body], cancellationToken);
            enqueued += group.Count();
        }

        _logger.LogDebug("Event stream batch processed: {Read} read, {Enqueued} enqueued.",
            documents.Count, enqueued);
    }

    private sealed class PendingMessage
    {
        public PendingMessage(string topic, Message message, MessageOptions? options)
        {
            Topic = topic;
            Message = message;
            Options = options;
        }

        public string Topic { get; }
        public Message Message { get; }
        public MessageOptions? Options { get; }
    }
}
