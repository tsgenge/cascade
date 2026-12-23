using CascadeEsdm.ReadModel.Querying;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Composition;

public sealed class QueryRegistrationBuilder<TModel, TFilter>
{
    private readonly IServiceCollection _services;
    private readonly List<Action<IServiceCollection>> _registrations = [];

    internal QueryRegistrationBuilder(IServiceCollection services, object key)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        Key = key ?? throw new ArgumentNullException(nameof(key));
    }

    internal object Key { get; }

    internal object GetTranslatorKey<TStorageModel>()
    {
        return (Key, typeof(TStorageModel));
    }

    internal void ApplyRegistrations()
    {
        foreach (var registration in _registrations) {
            registration(_services);
        }
    }

    internal bool NotificationsEnabled { get; private set; }
    internal bool HasCustomNotificationGroupResolver { get; private set; }

    public QueryRegistrationBuilder<TModel, TFilter> WithNotifications()
    {
        NotificationsEnabled = true;
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithScopeResolver<TResolver>()
        where TResolver : class, IModelScopeResolver<TModel>
    {
        _registrations.Add(services => services.AddKeyedScoped<IModelScopeResolver<TModel>, TResolver>(Key));
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithNotificationGroupResolver<TResolver>()
        where TResolver : class, IModelNotificationGroupResolver<TModel>
    {
        _registrations.Add(services => services.AddKeyedScoped<IModelNotificationGroupResolver<TModel>, TResolver>(Key));
        HasCustomNotificationGroupResolver = true;
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithPageResultFactory<TFactory, TPageResult>()
        where TFactory : class, IPageResultFactory<TModel, TPageResult>
        where TPageResult : global::CascadeEsdm.SharedKernel.Querying.IPageResult<TModel>
    {
        _registrations.Add(services => services.AddKeyedScoped<IPageResultFactory<TModel, TPageResult>, TFactory>(Key));
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithSingleResultFactory<TFactory>()
        where TFactory : class, ISingleResultFactory<TModel>
    {
        _registrations.Add(services => services.AddKeyedScoped<ISingleResultFactory<TModel>, TFactory>(Key));
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithTranslator<TStorageModel, TTranslator>()
        where TTranslator : class, IQueryModelTranslator<TStorageModel, TModel>
    {
        _registrations.Add(services => services.AddKeyedScoped<IQueryModelTranslator<TStorageModel, TModel>, TTranslator>(GetTranslatorKey<TStorageModel>()));
        return this;
    }
}
