using CascadeEsdm.Contracts.Events;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Text.Json;

namespace CascadeEsdm.ReadModel.Projecting;

internal sealed class ProjectionListener : IHostedService
{
    private readonly IReadOnlyList<ProjectionListenerEndpoint> _endpoints;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly JsonSerializerOptions _serializerOptions;

    public ProjectionListener(IServiceScopeFactory scopeFactory,
        IReadOnlyList<ProjectionListenerEndpoint> endpoints, JsonSerializerOptions serializerOptions)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _serializerOptions = serializerOptions ?? throw new ArgumentNullException(nameof(serializerOptions));

        if (endpoints == null)
            throw new ArgumentNullException(nameof(endpoints));

        if (endpoints.Count == 0)
            throw new ArgumentException("At least one projection endpoint is required.", nameof(endpoints));

        _endpoints = endpoints;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var started = new List<ProjectionListenerEndpoint>(_endpoints.Count);

        try {
            foreach (var endpoint in _endpoints) {
                await endpoint.Receiver.StartAsync(
                    (message, token) => HandleMessageAsync(endpoint, message, token), cancellationToken);
                started.Add(endpoint);
            }
        }
        catch {
            foreach (var endpoint in started.AsEnumerable().Reverse()) {
                await endpoint.Receiver.StopAsync(CancellationToken.None);
            }

            throw;
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await Task.WhenAll(_endpoints.Select(endpoint => endpoint.Receiver.StopAsync(cancellationToken)));
    }

    private async Task HandleMessageAsync(ProjectionListenerEndpoint endpoint, Message message,
        CancellationToken cancellationToken)
    {
        ProjectionInvocationResult result;

        try {
            var envelope = JsonSerializer.Deserialize<EventEnvelope>(message.Body, _serializerOptions)
                           ?? throw new JsonException("Deserialised EventEnvelope was null.");

            await using var scope = _scopeFactory.CreateAsyncScope();
            result = await endpoint.ProjectAsync(scope.ServiceProvider, envelope);
        }
        catch (Exception ex) {
            var failure = ex as ProjectionListenerException ??
                          new ProjectionListenerException(
                              $"Error processing projection message for view {endpoint.ViewType.Name}.", ex);
            await endpoint.Receiver.ApplyActionAsync(message, MessageAction.DeadLetter, failure, cancellationToken);
            return;
        }

        if (ShouldComplete(result.Outcome)) {
            await endpoint.Receiver.ApplyActionAsync(message, MessageAction.Complete, null, cancellationToken);
            return;
        }

        var outcomeFailure = new ProjectionListenerException(
            $"Projection for view {endpoint.ViewType.Name} did not complete. Outcome: {result.Outcome}. {result.Message}");
        await endpoint.Receiver.ApplyActionAsync(message, MessageAction.DeadLetter, outcomeFailure, cancellationToken);
    }

    private static bool ShouldComplete(ProjectionOutcome outcome)
    {
        return outcome is ProjectionOutcome.Success or ProjectionOutcome.Stale or ProjectionOutcome.NotApplicable
            or ProjectionOutcome.RecordNotFound;
    }
}
