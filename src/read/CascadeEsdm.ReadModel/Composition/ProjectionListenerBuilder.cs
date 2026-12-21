using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Text.Json;

namespace CascadeEsdm.ReadModel.Composition;

public class ProjectionListenerBuilder
{
    private readonly IServiceCollection _services;
    private readonly string? _name;
    private readonly List<ProjectionListenerViewRegistration> _views = [];
    private JsonSerializerOptions? _serializerOptions;
    private string? _topic;

    internal ProjectionListenerBuilder(IServiceCollection services, string? name = null)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _name = name;
    }

    public ProjectionListenerBuilder WithTopic(string topic)
    {
        if (string.IsNullOrWhiteSpace(topic))
            throw new ArgumentException("Topic cannot be null or whitespace.", nameof(topic));

        _topic = topic;
        return this;
    }

    public ProjectionListenerBuilder WithSerialisationSettings(JsonSerializerOptions options)
    {
        _serializerOptions = options ?? throw new ArgumentNullException(nameof(options));
        return this;
    }

    public ProjectionListenerBuilder AddView<TView>(string? subscription = null)
        where TView : class, IView
    {
        var viewType = typeof(TView);

        if (_views.Any(view => view.ViewType == viewType))
            throw new InvalidOperationException(
                $"The view {viewType.FullName} has already been added. Only one projector subscription can be registered per view.");

        if (subscription != null && string.IsNullOrWhiteSpace(subscription))
            throw new ArgumentException("Subscription cannot be empty or whitespace.", nameof(subscription));

        var effectiveSubscription = subscription ?? viewType.Name;

        if (_views.Any(view => string.Equals(view.Subscription, effectiveSubscription, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException(
                $"The subscription '{effectiveSubscription}' is already used by another view. Subscriptions must be unique within a projection listener.");

        _views.Add(ProjectionListenerViewRegistration.Create<TView>(effectiveSubscription));
        return this;
    }

    internal void Build()
    {
        if (_services.Any(s => s.ServiceType == typeof(ProjectionListenerMarker)))
            throw new InvalidOperationException(
                "A projection listener is already registered. AddProjectionListener can only be called once per endpoint.");

        if (string.IsNullOrWhiteSpace(_topic))
            throw new InvalidOperationException("A projection topic is required, use WithTopic().");

        if (_views.Count == 0)
            throw new InvalidOperationException("At least one view is required. Call AddView<TView>().");

        var factoryRegistered = _name == null
            ? _services.Any(s => s.ServiceType == typeof(IMessageReceiverFactory) && !s.IsKeyedService)
            : _services.Any(s =>
                s.ServiceType == typeof(IMessageReceiverFactory) && s.IsKeyedService && Equals(s.ServiceKey, _name));

        if (!factoryRegistered)
            throw new InvalidOperationException(
                _name == null
                    ? "IMessageReceiverFactory is not registered. Call UsingAzureServiceBusReceiverFactory before AddProjectionListener."
                    : $"No IMessageReceiverFactory registered with key '{_name}'. Call UsingAzureServiceBusReceiverFactory with the matching name.");

        foreach (var view in _views) {
            var projectorType = typeof(IViewProjector<>).MakeGenericType(view.ViewType);
            var projectorRegistered = _services.Any(s => s.ServiceType == projectorType) ||
                                      _services.Any(s => s.ServiceType == typeof(IViewProjector<>));

            if (!projectorRegistered)
                throw new InvalidOperationException(
                    $"IViewProjector<{view.ViewType.Name}> is not registered. Call UsingProjection or register the projector before AddProjectionListener.");
        }

        var registrations = _views.ToArray();
        var topic = _topic;
        var serializerOptions = _serializerOptions ?? DefaultSerialisationSettings.ForMessageBus();

        _services.AddSingleton<ProjectionListenerMarker>();
        _services.AddTransient<IHostedService>(sp =>
        {
            var receiverFactory = _name == null
                ? sp.GetRequiredService<IMessageReceiverFactory>()
                : sp.GetRequiredKeyedService<IMessageReceiverFactory>(_name);
            var endpoints = registrations
                .Select(registration => registration.CreateEndpoint(
                    receiverFactory.CreateReceiver(topic, registration.Subscription)))
                .ToArray();
            return new ProjectionListener(sp.GetRequiredService<IServiceScopeFactory>(), endpoints, serializerOptions);
        });
    }
}

internal sealed class ProjectionListenerMarker
{
}
