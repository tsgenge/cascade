using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.WriteModel.EventStream;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CascadeEsdm.WriteModel.Composition;

public class EventStreamListenerBuilder
{
    private readonly IServiceCollection _services;
    private readonly string? _name;
    private Func<EventEnvelope, string>? _topicResolver;
    private Func<EventEnvelope, string?>? _sessionIdProvider;
    private JsonSerializerOptions? _serializerOptions;

    internal EventStreamListenerBuilder(IServiceCollection services, string? name = null)
    {
        _services = services;
        _name = name;
    }

    public EventStreamListenerBuilder WithTopic(string topicName)
    {
        if (string.IsNullOrWhiteSpace(topicName))
            throw new ArgumentException("Topic name cannot be null or whitespace.", nameof(topicName));

        _topicResolver = _ => topicName;
        return this;
    }

    public EventStreamListenerBuilder WithTopic(Func<EventEnvelope, string> topicFactory)
    {
        _topicResolver = topicFactory ?? throw new ArgumentNullException(nameof(topicFactory));
        return this;
    }

    public EventStreamListenerBuilder WithSessionIdProvider(Func<EventEnvelope, string?> sessionIdProvider)
    {
        _sessionIdProvider = sessionIdProvider;
        return this;
    }

    public EventStreamListenerBuilder WithSerialisationSettings(JsonSerializerOptions options)
    {
        _serializerOptions = options ?? throw new ArgumentNullException(nameof(options));
        return this;
    }

    internal void Build()
    {
        if (_services.Any(s => s.ServiceType == typeof(EventStreamListenerMarker)))
            throw new InvalidOperationException(
                "An event stream listener is already registered. AddEventStreamListener can only be called once.");

        var feedRegistered = _services.Any(s =>
            s.ServiceType.IsGenericType &&
            s.ServiceType.GetGenericTypeDefinition() == typeof(IEventStreamFeed<>));

        if (!feedRegistered)
            throw new InvalidOperationException(
                "IEventStreamFeed is not registered. Call UsingCosmosDbStorage before AddEventStreamListener.");

        var senderRegistered = _name == null
            ? _services.Any(s => s.ServiceType == typeof(IMessageSender) && !s.IsKeyedService)
            : _services.Any(s =>
                s.ServiceType == typeof(IMessageSender) && s.IsKeyedService && Equals(s.ServiceKey, _name));

        if (!senderRegistered)
            throw new InvalidOperationException(
                _name == null
                    ? "IMessageSender is not registered. Call UsingAzureServiceBusSender before AddEventStreamListener."
                    : $"No IMessageSender registered with key '{_name}'. Call UsingAzureServiceBusSender with the matching name.");

        if (_topicResolver == null)
            throw new InvalidOperationException("An event stream topic is required, use WithTopic().");

        var topicResolver = _topicResolver;
        var sessionIdProvider = _sessionIdProvider ?? (envelope => envelope.Subject.Value);
        var options = _serializerOptions ?? DefaultSerialisationSettings.ForMessageBus();

        _services.AddSingleton<EventStreamListenerMarker>();

        _services.AddTransient<IHostedService>(sp =>
        {
            var feed = sp.GetRequiredService<IEventStreamFeed<EventDocument>>();
            var sender = _name == null
                ? sp.GetRequiredService<IMessageSender>()
                : sp.GetRequiredKeyedService<IMessageSender>(_name);
            var logger = sp.GetRequiredService<ILogger<EventStreamListener>>();
            return new EventStreamListener(feed, sender, options, topicResolver, sessionIdProvider, logger);
        });
    }
}

internal sealed class EventStreamListenerMarker
{
}
