using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Querying;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Composition;

public sealed class ReadModelQueryingBuilder
{
    private readonly HashSet<string> _registrations = new(StringComparer.Ordinal);
    private readonly IServiceCollection _services;

    internal ReadModelQueryingBuilder(IServiceCollection services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    public ReadModelQueryingBuilder AddViewQuery<TView, TFilter, TQuery, TPageResult, TConfiguration>(
        Action<QueryRegistrationBuilder<TView, TFilter>>? configure = null)
        where TView : IView
        where TQuery : ISingleQuery
        where TPageResult : IPageResult<TView>
        where TConfiguration : QueryConfiguration<TView, TFilter>, new()
    {
        var registration = BeginRegistration<TView, TFilter, TPageResult>(configure);
        _services.AddScoped<IModelScopeResolver<TView>, ViewModelScopeResolver<TView>>();
        _services.AddScoped<IModelNotificationGroupResolver<TView>, DefaultNotificationGroupResolver<TView>>();

        RegisterHandler<TView, TFilter, TQuery, TView, TPageResult, TConfiguration>(registration);
        _services.AddScoped<IViewQueryHandler<TView, TFilter, TQuery, TPageResult>>(sp =>
            new ViewQueryHandlerAdapter<TView, TFilter, TQuery, TPageResult>(
                sp.GetRequiredService<IQueryHandler<TView, TFilter, TQuery, TPageResult>>()));
        return this;
    }

    public ReadModelQueryingBuilder AddQuery<TModel, TFilter, TQuery, TPageResult, TStorageModel, TConfiguration>(
        Action<QueryRegistrationBuilder<TModel, TFilter>>? configure = null)
        where TQuery : ISingleQuery
        where TPageResult : IPageResult<TModel>
        where TConfiguration : QueryConfiguration<TModel, TFilter>, new()
    {
        var registration = BeginRegistration<TModel, TFilter, TPageResult>(configure);
        ValidateNonViewNotificationResolver<TModel, TFilter, TPageResult>(registration);
        _services.AddScoped<IModelScopeResolver<TModel>, StaticModelScopeResolver<TModel>>();
        _services.AddScoped<IModelNotificationGroupResolver<TModel>, DefaultNotificationGroupResolver<TModel>>();

        RegisterHandler<TModel, TFilter, TQuery, TStorageModel, TPageResult, TConfiguration>(registration);
        return this;
    }

    public ReadModelQueryingBuilder AddQuery<TModel, TFilter, TQuery, TPageResult, TStorageModel, TConfiguration, TTranslator>(
        Action<QueryRegistrationBuilder<TModel, TFilter>>? configure = null)
        where TQuery : ISingleQuery
        where TPageResult : IPageResult<TModel>
        where TConfiguration : QueryConfiguration<TModel, TFilter>, new()
        where TTranslator : class, IQueryModelTranslator<TStorageModel, TModel>
    {
        return AddQuery<TModel, TFilter, TQuery, TPageResult, TStorageModel, TConfiguration>(registration =>
        {
            registration.WithTranslator<TStorageModel, TTranslator>();
            configure?.Invoke(registration);
        });
    }

    private QueryRegistrationBuilder<TModel, TFilter> BeginRegistration<TModel, TFilter, TPageResult>(
        Action<QueryRegistrationBuilder<TModel, TFilter>>? configure)
        where TPageResult : IPageResult<TModel>
    {
        var key = typeof(TModel).AssemblyQualifiedName + "|" + typeof(TFilter).AssemblyQualifiedName;
        if (!_registrations.Add(key) ||
            _services.Any(d => d.ServiceType == typeof(CompiledQueryTemplate<TModel, TFilter>)))
            throw new QueryConfigurationException(
                $"A query for model {typeof(TModel).Name} and filter {typeof(TFilter).Name} has already been registered.");

        var continuous = typeof(IContinuousPageFilter).IsAssignableFrom(typeof(TFilter));
        var indexed = typeof(IIndexedPageFilter).IsAssignableFrom(typeof(TFilter));
        if (continuous == indexed)
            throw new QueryConfigurationException(
                $"The filter {typeof(TFilter).Name} must implement exactly one of IContinuousPageFilter or IIndexedPageFilter.");

        var registration = new QueryRegistrationBuilder<TModel, TFilter>(_services);
        configure?.Invoke(registration);

        var resultNotifies = typeof(INotifyingResult).IsAssignableFrom(typeof(TPageResult));
        if (resultNotifies != registration.NotificationsEnabled) {
            throw new QueryConfigurationException(registration.NotificationsEnabled
                ? $"The page result {typeof(TPageResult).Name} must implement INotifyingResult when notifications are enabled."
                : $"The page result {typeof(TPageResult).Name} implements INotifyingResult; call WithNotifications().");
        }

        return registration;
    }

    private static void ValidateNonViewNotificationResolver<TModel, TFilter, TPageResult>(
        QueryRegistrationBuilder<TModel, TFilter> registration)
        where TPageResult : IPageResult<TModel>
    {
        if (!typeof(IView).IsAssignableFrom(typeof(TModel)) && registration.NotificationsEnabled &&
            !registration.HasCustomNotificationGroupResolver) {
            throw new QueryConfigurationException(
                $"Notification enrichment for non-IView model {typeof(TModel).Name} requires a custom notification group resolver.");
        }
    }

    private void RegisterHandler<TModel, TFilter, TQuery, TStorageModel, TPageResult, TConfiguration>(
        QueryRegistrationBuilder<TModel, TFilter> registration)
        where TQuery : ISingleQuery
        where TPageResult : IPageResult<TModel>
        where TConfiguration : QueryConfiguration<TModel, TFilter>, new()
    {
        var template = new TConfiguration().Build();
        _services.AddSingleton(template);
        _services.AddScoped<IPageResultFactory<TModel, TPageResult>, DefaultPageResultFactory<TModel, TPageResult>>();
        _services.AddScoped<ISingleResultFactory<TModel>, DefaultSingleResultFactory<TModel>>();
        registration.ApplyRegistrations();

        _services.AddScoped<IQueryHandler<TModel, TFilter, TQuery, TPageResult>>(sp =>
        {
            var translator = sp.GetServices<IQueryModelTranslator<TStorageModel, TModel>>().LastOrDefault() ??
                             CreateDefaultTranslator<TStorageModel, TModel>();
            var notificationGroupResolver = sp.GetServices<IModelNotificationGroupResolver<TModel>>().LastOrDefault();
            return new QueryHandler<TModel, TFilter, TQuery, TStorageModel, TPageResult>(
                sp.GetRequiredService<CompiledQueryTemplate<TModel, TFilter>>(),
                sp.GetRequiredService<IQueryStorage<TStorageModel>>(),
                translator,
                sp.GetServices<IModelScopeResolver<TModel>>().LastOrDefault() ??
                throw new QueryConfigurationException($"No scope resolver is registered for {typeof(TModel).Name}."),
                notificationGroupResolver,
                sp.GetServices<IPageResultFactory<TModel, TPageResult>>().LastOrDefault() ??
                throw new QueryConfigurationException($"No page result factory is registered for {typeof(TModel).Name}."),
                sp.GetServices<ISingleResultFactory<TModel>>().LastOrDefault() ??
                throw new QueryConfigurationException($"No single result factory is registered for {typeof(TModel).Name}."),
                registration.NotificationsEnabled);
        });

    }
    private static IQueryModelTranslator<TStorageModel, TModel> CreateDefaultTranslator<TStorageModel, TModel>()
    {
        if (typeof(TStorageModel) != typeof(TModel))
            throw new QueryConfigurationException(
                $"The query model {typeof(TModel).Name} uses storage model {typeof(TStorageModel).Name}; register a custom translator.");

        return (IQueryModelTranslator<TStorageModel, TModel>)(object)new IdentityQueryModelTranslator<TModel>();
    }
}

public static class QueryingReadModelBuilderExtensions
{
    public static ReadModelBuilder UsingQuerying(this ReadModelBuilder builder,
        Action<ReadModelQueryingBuilder> configure)
    {
        if (builder == null)
            throw new ArgumentNullException(nameof(builder));
        if (configure == null)
            throw new ArgumentNullException(nameof(configure));

        var queryingBuilder = new ReadModelQueryingBuilder(builder.Services);
        configure(queryingBuilder);
        return builder;
    }
}
