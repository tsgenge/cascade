using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;
using FluentAssertions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying;

public class QueryHandlerValidationTests
{
    [Fact]
    public async Task GetPageAsync_WhenFilterIsNull_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        var act = () => sut.GetPageAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("filter");
    }

    [Fact]
    public async Task GetSingleAsync_WhenQueryIsNull_ThrowsArgumentNullException()
    {
        var sut = CreateSut();

        var act = () => sut.GetSingleAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("query");
    }

    [Fact]
    public async Task GetSingleAsync_WhenSecurityContextIsMissing_ThrowsQueryValidationException()
    {
        var sut = CreateSut();
        var query = new ValidationSingleQuery(Guid.NewGuid()) { SecurityContext = null! };

        var act = () => sut.GetSingleAsync(query);

        await act.Should().ThrowAsync<QueryValidationException>()
            .WithMessage($"The query {nameof(ValidationSingleQuery)} must carry a security context.");
    }

    [Fact]
    public async Task GetPageAsync_WhenNotificationResolverIsMissing_ThrowsQueryConfigurationException()
    {
        var scopeResolver = Substitute.For<IModelScopeResolver<ValidationModel>>();
        scopeResolver.Resolve(Arg.Any<AuthenticatedContext>(), Arg.Any<Guid?>()).Returns(new ViewScope("scope"));
        var sut = CreateSut(scopeResolver: scopeResolver, notificationGroupResolver: null, enrichNotifications: true);

        var act = () => sut.GetPageAsync(new ValidationFilter());

        await act.Should().ThrowAsync<QueryConfigurationException>()
            .WithMessage($"Notification enrichment for {nameof(ValidationModel)} requires an IModelNotificationGroupResolver.");
    }

    [Fact]
    public void DefaultPageResultFactory_WhenContinuousResultTypeIsUnsupported_ThrowsQueryConfigurationException()
    {
        var factory = new DefaultPageResultFactory<ValidationModel, UnsupportedPageResult>();

        var act = () => factory.CreateContinuousPage([], null, null);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The default page result factory cannot create {nameof(UnsupportedPageResult)}*");
    }

    [Fact]
    public void DefaultPageResultFactory_WhenIndexedResultTypeIsUnsupported_ThrowsQueryConfigurationException()
    {
        var factory = new DefaultPageResultFactory<ValidationModel, UnsupportedPageResult>();

        var act = () => factory.CreateIndexedPage([], 0, 0, 10, null);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The default page result factory cannot create {nameof(UnsupportedPageResult)}*");
    }

    private static QueryHandler<ValidationModel, ValidationFilter, ValidationSingleQuery, ValidationModel, PageResult<ValidationModel>> CreateSut(
        IModelScopeResolver<ValidationModel>? scopeResolver = null,
        IModelNotificationGroupResolver<ValidationModel>? notificationGroupResolver = null,
        bool enrichNotifications = false)
    {
        scopeResolver ??= Substitute.For<IModelScopeResolver<ValidationModel>>();
        var storage = Substitute.For<IQueryStorage<ValidationModel>>();
        storage.Capabilities.Returns(new QueryStorageCapabilities(true, true));
        return new QueryHandler<ValidationModel, ValidationFilter, ValidationSingleQuery, ValidationModel, PageResult<ValidationModel>>(
            new ValidationQueryConfiguration().Build(),
            storage,
            new IdentityQueryModelTranslator<ValidationModel>(),
            scopeResolver,
            notificationGroupResolver,
            new DefaultPageResultFactory<ValidationModel, PageResult<ValidationModel>>(),
            new DefaultSingleResultFactory<ValidationModel>(),
            enrichNotifications);
    }

    public class ValidationModel
    {
        public Guid Id { get; set; }
    }

    public class ValidationFilter : IContinuousPageFilter
    {
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
        public int PageSize { get; set; } = 10;
        public string? ContinuationToken { get; set; }
    }

    public class ValidationSingleQuery : ISingleQuery
    {
        public ValidationSingleQuery(Guid id)
        {
            Id = id;
        }

        public Guid Id { get; }
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
    }

    public class UnsupportedPageResult : IPageResult<ValidationModel>
    {
        public IReadOnlyList<ValidationModel> Page { get; } = [];
    }

    private sealed class ValidationQueryConfiguration : QueryConfiguration<ValidationModel, ValidationFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<ValidationModel, ValidationFilter> query)
        {
            query.Key(m => m.Id);
        }
    }
}
