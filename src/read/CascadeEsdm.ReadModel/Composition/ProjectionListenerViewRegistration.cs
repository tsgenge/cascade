using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;

namespace CascadeEsdm.ReadModel.Composition;

internal sealed class ProjectionListenerViewRegistration
{
    private readonly Func<IMessageReceiver, ProjectionListenerEndpoint> _endpointFactory;

    private ProjectionListenerViewRegistration(Type viewType, string subscription,
        Func<IMessageReceiver, ProjectionListenerEndpoint> endpointFactory)
    {
        ViewType = viewType;
        Subscription = subscription;
        _endpointFactory = endpointFactory;
    }

    public Type ViewType { get; }
    public string Subscription { get; }

    public static ProjectionListenerViewRegistration Create<TView>(string subscription)
        where TView : class, IView
    {
        return new ProjectionListenerViewRegistration(typeof(TView), subscription,
            receiver => new ProjectionListenerEndpoint<TView>(receiver, subscription));
    }

    public ProjectionListenerEndpoint CreateEndpoint(IMessageReceiver receiver)
    {
        return _endpointFactory(receiver);
    }
}
