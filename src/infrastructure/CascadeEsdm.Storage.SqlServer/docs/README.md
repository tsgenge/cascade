# CascadeEsdm.Storage.SqlServer

SQL Server 2025 read-model query and projection persistence provider for the [Cascade ESDM](https://github.com/tsgenge/cascade) framework.

## Installation

```bash
dotnet add package CascadeEsdm.Storage.SqlServer
```

## Usage

Register the provider in infrastructure before composing projections or queries:

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infrastructure => infrastructure
        .UsingSqlServerStorage(sql => sql.WithConnectionString(connectionString)))
    .WithReadModel(read => read
        .UsingProjection(projection => projection.AddView<MyView>())
        .UsingQuerying(querying => querying
            .AddViewQuery<MyView, MyFilter, MySingleQuery, NotifyingIndexedPageResult<MyView>, MyQueryConfiguration>(
                registration => registration.WithNotifications()))));
```

The provider owns its private `[cascade_read].[ReadModels]` schema and creates it automatically. SQL Server 2025 with database compatibility level 170 or higher is required because typed pattern predicates use `REGEXP_LIKE`.

SQL Server query storage supports indexed paging. Continuous paging requests fail with `QueryCapabilityException` before execution. All filter values are parameterised; consumers configure logical model properties rather than SQL columns, JSON paths, or query fragments.

## Documentation

For full documentation, conventions, and examples: [github.com/tsgenge/cascade](https://github.com/tsgenge/cascade)
