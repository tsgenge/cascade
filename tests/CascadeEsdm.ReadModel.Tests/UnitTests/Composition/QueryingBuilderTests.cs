using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class QueryingBuilderTests
{
    [Fact]
    public void AddQuery_WhenValidNonViewRegistration_ComposesAndResolvesHandler()
    {
        var services = CreateServices();

        var act = () => ComposeValid(services);

        act.Should().NotThrow();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetService<IQueryHandler<CompositionModel, CompositionFilter, CompositionSingleQuery,
            PageResult<CompositionModel>>>().Should().NotBeNull();
    }

    [Fact]
    public void AddQuery_WhenDuplicateModelAndFilterAcrossInvocations_ThrowsConfigurationException()
    {
        var services = CreateServices();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, CompositionFilter, CompositionSingleQuery, PageResult<CompositionModel>,
                        CompositionModel, CompositionQueryConfiguration>())
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, CompositionFilter, CompositionSingleQuery, PageResult<CompositionModel>,
                        CompositionModel, CompositionQueryConfiguration>())));

        act.Should().Throw<QueryConfigurationException>().WithMessage("*already been registered*");
    }

    [Fact]
    public void AddQuery_WhenFilterHasNoPagingShape_ThrowsConfigurationException()
    {
        var services = CreateServices();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, NonPagingFilter, CompositionSingleQuery, PageResult<CompositionModel>,
                        CompositionModel, NonPagingQueryConfiguration>())));

        act.Should().Throw<QueryConfigurationException>().WithMessage("*exactly one*");
    }

    [Fact]
    public void AddQuery_WhenNonViewNotificationsHaveNoCustomGroupResolver_ThrowsConfigurationException()
    {
        var services = CreateServices();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, CompositionFilter, CompositionSingleQuery,
                        NotifyingPageResult<CompositionModel>, CompositionModel, CompositionQueryConfiguration>(
                        registration => registration.WithNotifications()))));

        act.Should().Throw<QueryConfigurationException>().WithMessage("*requires a custom notification group resolver*");
    }

    [Fact]
    public void AddQuery_WhenNotifyingResultWithoutNotificationOptIn_ThrowsConfigurationException()
    {
        var services = CreateServices();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, CompositionFilter, CompositionSingleQuery,
                        NotifyingPageResult<CompositionModel>, CompositionModel, CompositionQueryConfiguration>())));

        act.Should().Throw<QueryConfigurationException>().WithMessage("*call WithNotifications*");
    }

    [Fact]
    public void AddQuery_WhenNotificationsEnabledWithPlainResult_ThrowsConfigurationException()
    {
        var services = CreateServices();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, CompositionFilter, CompositionSingleQuery,
                        PageResult<CompositionModel>, CompositionModel, CompositionQueryConfiguration>(
                        registration => registration.WithNotifications()
                            .WithNotificationGroupResolver<CompositionNotificationGroupResolver>()))));

        act.Should().Throw<QueryConfigurationException>().WithMessage("*must implement INotifyingResult*");
    }

    [Fact]
    public async Task AddQuery_WhenCustomExtensionsRegistered_UsesThem()
    {
        var services = CreateServices();
        ComposeValid(services, registration => registration
            .WithScopeResolver<CustomScopeResolver>()
            .WithPageResultFactory<CustomPageResultFactory, PageResult<CompositionModel>>());
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IQueryHandler<CompositionModel, CompositionFilter,
            CompositionSingleQuery, PageResult<CompositionModel>>>();

        var result = await handler.GetPageAsync(new CompositionFilter());

        result.Should().BeOfType<PageResult<CompositionModel>>();
        CustomScopeResolver.ResolveCalls.Should().Be(1);
        CustomPageResultFactory.CreateCalls.Should().Be(1);
    }

    [Fact]
    public void AddViewQuery_WhenValidViewRegistration_RegistersViewSpecialisation()
    {
        var services = CreateServices();
        services.AddSingleton(typeof(IQueryStorage<>), typeof(CompositionStorage<>));

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddViewQuery<CompositionView, CompositionFilter, CompositionSingleQuery,
                        PageResult<CompositionView>, CompositionViewQueryConfiguration>())));

        act.Should().NotThrow();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetService<IViewQueryHandler<CompositionView, CompositionFilter, CompositionSingleQuery,
            PageResult<CompositionView>>>().Should().NotBeNull();
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(typeof(IQueryStorage<>), typeof(CompositionStorage<>));
        return services;
    }

    private static void ComposeValid(IServiceCollection services,
        Action<QueryRegistrationBuilder<CompositionModel, CompositionFilter>>? configure = null)
    {
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<CompositionModel, CompositionFilter, CompositionSingleQuery, PageResult<CompositionModel>,
                        CompositionModel, CompositionQueryConfiguration>(configure))));
    }

    public class CompositionModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class CompositionFilter : IContinuousPageFilter
    {
        public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
        public Guid? ParentId { get; set; }
        public int PageSize { get; set; } = 10;
        public string? ContinuationToken { get; set; }
        public string? Name { get; set; }
    }

    public class NonPagingFilter : IQueryContext
    {
        public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
        public Guid? ParentId { get; set; }
        public string? Name { get; set; }
    }

    public class CompositionSingleQuery : ISingleQuery
    {
        public Guid Id { get; set; }
        public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
        public Guid? ParentId { get; set; }
    }

    private class CompositionQueryConfiguration : QueryConfiguration<CompositionModel, CompositionFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<CompositionModel, CompositionFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.Name).EqualTo(x => x.Name);
        }
    }

    private class NonPagingQueryConfiguration : QueryConfiguration<CompositionModel, NonPagingFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<CompositionModel, NonPagingFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.Name).EqualTo(x => x.Name);
        }
    }

    private class CompositionStorage<TModel> : IQueryStorage<TModel>
    {
        public QueryStorageCapabilities Capabilities { get; } = new(true, false);

        public Task<TModel?> GetSingleAsync(CompiledQuery query, Guid key, ViewScope scope,
            CancellationToken token = default)
        {
            return Task.FromResult<TModel?>(default);
        }

        public Task<ContinuousStoragePage<TModel>> GetContinuousPageAsync(CompiledQuery query, ViewScope scope,
            ContinuousQueryPageRequest page, CancellationToken token = default)
        {
            return Task.FromResult(new ContinuousStoragePage<TModel>([], null));
        }

        public Task<IndexedStoragePage<TModel>> GetIndexedPageAsync(CompiledQuery query, ViewScope scope,
            IndexedQueryPageRequest page, CancellationToken token = default)
        {
            throw new QueryCapabilityException("Unsupported.");
        }
    }

    private class CompositionNotificationGroupResolver : IModelNotificationGroupResolver<CompositionModel>
    {
        public NotificationGroup Resolve(ViewScope scope)
        {
            return scope.AsNotificationGroup();
        }
    }

    private class CustomScopeResolver : IModelScopeResolver<CompositionModel>
    {
        public static int ResolveCalls { get; private set; }

        public ViewScope Resolve(AuthenticatedContext securityContext, Guid? parentId)
        {
            ResolveCalls++;
            return new ViewScope("custom-scope");
        }
    }

    private class CustomPageResultFactory : IPageResultFactory<CompositionModel, PageResult<CompositionModel>>
    {
        public static int CreateCalls { get; private set; }

        public PageResult<CompositionModel> CreateContinuousPage(IReadOnlyList<CompositionModel> page,
            string? continuationToken, NotificationGroup? notificationGroup)
        {
            CreateCalls++;
            return new PageResult<CompositionModel>(page, new PageContinuationToken(continuationToken));
        }

        public PageResult<CompositionModel> CreateIndexedPage(IReadOnlyList<CompositionModel> page, int totalCount,
            int pageIndex, int pageSize, NotificationGroup? notificationGroup)
        {
            throw new QueryCapabilityException("Unsupported.");
        }
    }

    [CascadeEsdm.ReadModel.Views.PartitionFormat("composition")]
    public class CompositionView : CascadeEsdm.ReadModel.Views.IView
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = new List<string>();
    }

    private class CompositionViewQueryConfiguration : QueryConfiguration<CompositionView, CompositionFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<CompositionView, CompositionFilter> query)
        {
            query.Key(x => x.Id);
        }
    }
}
