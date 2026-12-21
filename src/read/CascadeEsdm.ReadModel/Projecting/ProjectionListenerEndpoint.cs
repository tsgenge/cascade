using CascadeEsdm.Contracts.Events;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Projecting;

internal abstract class ProjectionListenerEndpoint
{
    protected ProjectionListenerEndpoint(IMessageReceiver receiver, string subscription, Type viewType)
    {
        Receiver = receiver ?? throw new ArgumentNullException(nameof(receiver));
        Subscription = string.IsNullOrWhiteSpace(subscription)
            ? throw new ArgumentException("Subscription cannot be null or whitespace.", nameof(subscription))
            : subscription;
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));
    }

    public IMessageReceiver Receiver { get; }
    public string Subscription { get; }
    public Type ViewType { get; }

    public abstract Task<ProjectionInvocationResult> ProjectAsync(IServiceProvider serviceProvider,
        EventEnvelope envelope);
}

internal sealed class ProjectionListenerEndpoint<TView> : ProjectionListenerEndpoint
    where TView : class, IView
{
    public ProjectionListenerEndpoint(IMessageReceiver receiver, string subscription)
        : base(receiver, subscription, typeof(TView))
    {
    }

    public override async Task<ProjectionInvocationResult> ProjectAsync(IServiceProvider serviceProvider,
        EventEnvelope envelope)
    {
        var projector = serviceProvider.GetRequiredService<IViewProjector<TView>>();
        var result = await projector.ProjectAsync(envelope);
        return new ProjectionInvocationResult(result.Outcome, result.ToMessage());
    }
}

internal sealed class ProjectionInvocationResult
{
    public ProjectionInvocationResult(ProjectionOutcome outcome, string message)
    {
        Outcome = outcome;
        Message = message;
    }

    public ProjectionOutcome Outcome { get; }
    public string Message { get; }
}
