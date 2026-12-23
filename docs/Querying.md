# Read Model Querying

## Overview

Cascade querying is a storage-neutral read-side pipeline. Consumers define small filter and single-query types near their read models, configure model-property mappings fluently, and resolve a typed query handler from DI. The framework compiles the filter into a typed provider-neutral query specification. Storage providers translate that specification at the provider edge.

Consumers do not write Cosmos SQL, SQL Server T-SQL, JSON paths, column names, or provider-specific regular-expression syntax. All query keys are `Guid` values.

The base query abstractions support ordinary DTOs. The ESDM view specialisation constrains the model to `IView` and resolves the same logical scope used by projection and view notifications.

---

## Provider capabilities

| Provider | Public paging shape | Notes |
|---|---|---|
| Cosmos DB | Continuous paging | Uses provider-opaque continuation tokens. Each request reads at most one provider page with the requested `MaxItemCount`. Indexed paging is rejected with `QueryCapabilityException`. |
| SQL Server 2025 | Indexed paging | Provides zero-based page index, filtered/scoped total count, and page metadata. Continuous paging is rejected with `QueryCapabilityException`. Requires database compatibility level 170 or higher. |

A page size must be positive and is a maximum, not a minimum. Continuous tokens are opaque; do not parse or construct them in application code. A null continuation token means paging is complete. Invalid or foreign continuation tokens fail with `QueryValidationException` rather than silently restarting.

For indexed paging, page index is zero-based. `TotalCount` applies the same filter and scope but not paging. Out-of-range pages are empty while count metadata remains correct.

---

## Step 1 — Define filter and single-query types

A paged filter implements exactly one of `IContinuousPageFilter` or `IIndexedPageFilter`. A single-row query implements `ISingleQuery`. Both carry an `AuthenticatedContext` and an optional parent ID through `IQueryContext`.

```csharp
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.ReadModel.Querying;

public class OrderFilter : IIndexedPageFilter
{
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 50;

    public string? Search { get; set; }
    public string? Status { get; set; }
    public QueryRange<decimal>? TotalRange { get; set; }
    public QueryPattern? ReferencePattern { get; set; }
    public bool Active { get; set; }
}

public sealed class OrderQuery : ISingleQuery
{
    public OrderQuery(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; }
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
}
```

`SecurityContext` is required when executing either shape. `ParentId` is required when the queried view's `[PartitionFormat]` contains `{partitionId}`; otherwise it may be null.

---

## Step 2 — Configure model-property mappings

Create one `QueryConfiguration<TModel, TFilter>` for the model/filter pair. Every configuration must explicitly map the logical `Guid` key, conventionally `Id`.

```csharp
using CascadeEsdm.ReadModel.Querying;

internal class OrderQueryConfiguration : QueryConfiguration<OrderView, OrderFilter>
{
    protected override void Configure(QueryConfigurationBuilder<OrderView, OrderFilter> query)
    {
        query.Key(x => x.Id)
            .Filter(x => x.Search).StringContainsIn(x => x.Reference, x => x.Status)
            .Filter(x => x.Status).EqualTo(x => x.Status)
            .Filter(x => x.TotalRange).RangeOf(x => x.Total)
            .Filter(x => x.ReferencePattern).PatternIn(x => x.Reference)
            .Filter(x => x.Active).EqualTo(x => x.Active)
            .OrderBy(x => x.Reference)
            .ThenByDescending(x => x.Total);
    }
}
```

### Filter semantics

- Null filter values omit their predicates.
- Non-nullable values always participate. `0`, `false`, and empty string are values, not implicit omissions.
- Predicates from different filter properties combine with AND.
- Multiple target model properties for one filter property combine with OR, preserving parentheses.
- String equality is case-sensitive.
- String containment is case-insensitive.
- Array containment means the target collection contains the single supplied filter value.
- `QueryRange<T>` boundaries are inclusive. A null boundary is open, whether the range is created with `From`, `UpTo`, or `Between`; two null boundaries omit the predicate. Inverted non-null boundaries fail validation.
- Supported range boundary types are the common numeric types: `byte`, `short`, `int`, `long`, `float`, `double`, and `decimal`.
- Decimal equality, array values, ordering, and range boundaries support at most 15 total integer and fractional digits, with at most 10 fractional digits. This conservative contract keeps values distinct across Cosmos numeric querying and SQL Server `decimal(38, 10)` representation. Rows and query values outside that common cross-provider contract are unsupported; unsupported query values fail with `QueryValidationException` before execution rather than being rounded or collapsed.
- Supported scalar equality and array-element types are string, boolean, `Guid`, and those numeric types, subject to the decimal contract above.
- `QueryPattern` supports case-sensitive or case-insensitive matching. Use the conservative common subset: literals, anchors, character classes, ordinary or non-capturing groups, alternation, quantifiers, and standard escapes. Lookarounds, backreferences, named groups, inline options, atomic groups, comments, and conditional constructs are rejected before provider execution.
- If no ordering is configured, the logical key ascending is used. Otherwise the logical key ascending is appended as the unique tie-breaker unless already present.

Configuration maps logical model properties only. Providers own the physical representation of those properties.

---

## Step 3 — Compose the query

For an `IView`, use `AddViewQuery` and choose the result type matching the paging shape:

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infrastructure => infrastructure
        .UsingSqlServerStorage(sql => sql
            .WithConnectionString(sqlConnectionString)))
    .WithReadModel(read => read
        .UsingQuerying(querying => querying
            .AddViewQuery<OrderView, OrderFilter, OrderQuery,
                IndexedPageResult<OrderView>, OrderQueryConfiguration>())));
```

Resolve the ESDM-specialised interface:

```csharp
var handler = serviceProvider.GetRequiredService<
    IViewQueryHandler<OrderView, OrderFilter, OrderQuery, IndexedPageResult<OrderView>>>();

var page = await handler.GetPageAsync(new OrderFilter
{
    SecurityContext = authenticatedContext,
    Search = "urgent",
    PageIndex = 0,
    PageSize = 25
});

var single = await handler.GetSingleAsync(new OrderQuery(orderId)
{
    SecurityContext = authenticatedContext
});
```

For Cosmos continuous paging, implement `IContinuousPageFilter` and use `PageResult<TView>` or `NotifyingPageResult<TView>`. For SQL Server indexed paging, implement `IIndexedPageFilter` and use `IndexedPageResult<TView>` or `NotifyingIndexedPageResult<TView>`.

A single-row miss is not an infrastructure exception. `ISingleResult<T>.Result` is null for an ordinary miss. Storage/runtime failures propagate rather than masquerading as misses.

---

## Notification-enriched results

Opt in with `WithNotifications()` and use a page result type implementing `INotifyingResult`:

```csharp
.AddViewQuery<OrderView, OrderFilter, OrderQuery,
    NotifyingIndexedPageResult<OrderView>, OrderQueryConfiguration>(
    registration => registration.WithNotifications())
```

The page result and single result then carry the logical `NotificationGroup` for the resolved scope. A single miss still carries that group so a client can observe a later add.

For `IView` models, scope and notification groups derive from the same `[PartitionFormat]` logic used by projection. For non-`IView` models, notification enrichment requires a custom `IModelNotificationGroupResolver<TModel>`.

---

## Non-`IView` DTOs and custom storage models

The base `AddQuery` registration does not require `IView`. It can use a custom storage model and translator:

```csharp
.AddQuery<MonsterListItem, MonsterFilter, MonsterQuery,
    NotifyingPageResult<MonsterListItem>, MonsterStorageRow, MonsterQueryConfiguration>(
    registration => registration
        .WithNotifications()
        .WithNotificationGroupResolver<MonsterNotificationGroupResolver>()
        .WithTranslator<MonsterStorageRow, MonsterStorageTranslator>())
```

A custom provider implements `IQueryStorage<TStorageModel>`. It receives only:

- the compiled provider-neutral query specification, which the handler populates with the resolved execution scope and page request as well as typed predicates and ordering;
- the `Guid` key for single-row lookup;
- exactly one logical `ViewScope` as a separate storage argument;
- a continuous or indexed page request as a separate storage argument.

It does not receive the consumer filter or single-query type. A custom `IQueryModelTranslator<TStorageModel, TModel>` converts storage rows into the returned model. When the storage model and returned model are the same type, the identity translator is used automatically.

Other optional extension points are:

| Extension point | Purpose |
|---|---|
| `WithScopeResolver<TResolver>()` | Custom logical scope resolution |
| `WithNotificationGroupResolver<TResolver>()` | Custom notification-group derivation |
| `WithPageResultFactory<TFactory, TPageResult>()` | Custom page result construction |
| `WithSingleResultFactory<TFactory>()` | Custom single result construction |
| `WithTranslator<TStorageModel, TTranslator>()` | Custom storage-model translation |

These overrides are isolated to the model/filter registration on which they are declared. Two filters over the same model can therefore use different scope resolvers, notification resolvers, translators, and result factories without inheriting each other's overrides.

---

## SQL Server provider

Register `CascadeEsdm.Storage.SqlServer` in infrastructure:

```csharp
infra.UsingSqlServerStorage(sql => sql
    .WithConnectionString(connectionString))
```

The provider creates and owns its private `[cascade_read].[ReadModels]` schema. It supports indexed paging only and uses typed `Microsoft.Data.SqlClient` parameters. Pattern predicates use SQL Server 2025 `REGEXP_LIKE`; the database compatibility level must be at least 170.

---

## Cosmos provider

Cosmos query storage supports continuous paging only. Public page execution uses the requested positive `MaxItemCount` and at most one `ReadNextAsync` call per request; it does not drain the iterator or inflate the requested page size. Continuation tokens are provider-opaque.

---

## Validation and failure behaviour

- Missing key mappings, duplicate filter mappings, duplicate ordering properties, invalid expression paths, incompatible value types, and filters implementing both/neither paging shapes fail with `QueryConfigurationException` or `QueryValidationException` before execution.
- Unsupported provider/paging combinations fail with `QueryCapabilityException` before execution.
- Invalid property paths and unsupported value types fail before provider execution.
- Null comparison values are invalid rather than silently executed; null filter values must be omitted before compilation. Empty string containment is invalid because it would match every row.
- Scope routing is not authorisation. It selects exactly one logical view scope and does not enforce claims or `ClientPermissions`.

---

## Related documentation

- [ReadModel.md](ReadModel.md) — view projection configuration and partition formats
- [CompositionUsage.md](CompositionUsage.md) — composition patterns
- [ProjectionListener.md](ProjectionListener.md) — projecting published events into views
