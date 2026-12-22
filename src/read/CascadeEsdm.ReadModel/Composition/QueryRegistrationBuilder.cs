using CascadeEsdm.ReadModel.Querying;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Composition;

public sealed class QueryRegistrationBuilder<TModel, TFilter>
{
    private readonly IServiceCollection _services;
    private readonly List<Action<IServiceCollection>> _registrations = [];

    internal QueryRegistrationBuilder(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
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
        _registrations.Add(services => services.AddScoped<IModelScopeResolver<TModel>, TResolver>());
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithNotificationGroupResolver<TResolver>()
        where TResolver : class, IModelNotificationGroupResolver<TModel>
    {
        _registrations.Add(services => services.AddScoped<IModelNotificationGroupResolver<TModel>, TResolver>());
        HasCustomNotificationGroupResolver = true;
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithPageResultFactory<TFactory, TPageResult>()
        where TFactory : class, IPageResultFactory<TModel, TPageResult>
        where TPageResult : global::CascadeEsdm.SharedKernel.Querying.IPageResult<TModel>
    {
        _registrations.Add(services => services.AddScoped<IPageResultFactory<TModel, TPageResult>, TFactory>());
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithSingleResultFactory<TFactory>()
        where TFactory : class, ISingleResultFactory<TModel>
    {
        _registrations.Add(services => services.AddScoped<ISingleResultFactory<TModel>, TFactory>());
        return this;
    }

    public QueryRegistrationBuilder<TModel, TFilter> WithTranslator<TStorageModel, TTranslator>()
        where TTranslator : class, IQueryModelTranslator<TStorageModel, TModel>
    {
        _registrations.Add(services => services.AddScoped<IQueryModelTranslator<TStorageModel, TModel>, TTranslator>());
        return this;
    }
}
