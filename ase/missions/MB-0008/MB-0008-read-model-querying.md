---
id: MB-0008
title: Read model querying — storage-neutral query handlers
version: 1
status: draft
owner: Tim Genge
approver: Tim Genge
approved:
risk_tier: high
mentorship: ase/missions/MB-0008/mentorship/MP-MB-0008.md
mentorship_packs:
  - MP-cascade-core@4
runbook: WR-cascade-dotnet@4
mission_runbook: none
continuity_pack: ase/missions/MB-0008/continuity/CP-MB-0008.md
resolutions: []
created: 2026-12-22
---

# MB-0008: Read model querying — storage-neutral query handlers

## 1. Goal and intent [core]

- **Objective:** Implement the read-side `IQueryHandler` surface as a storage-neutral querying pipeline. The base abstractions are generic over the returned model and key type; the default derived surface remains the ESDM `IView`/`Guid` query handler. Developers define simple filters near their views, configure those filters fluently, and the framework compiles them into a provider-neutral query specification/AST. A small low-level storage contract applies that specification without knowing the filter or DTO types and returns storage models. The existing query-handler implementation orchestrates single-row lookup, paged querying, optional storage-model translation, result construction, scope resolution, and default notification enrichment for ESDM views. Cosmos DB is the only production storage provider delivered in this mission.
- **User value:** adopters can query ESDM projections with little more than a filter, a single-row query, and a cohesive fluent configuration, while transition/legacy consumers can reuse the same query-handler implementation against their own storage adapters and non-`IView` DTOs with `int`, `string`, `Guid`, or comparable key types. Storage providers can be added without changing query-handler logic or polluting the public abstractions with Cosmos SQL, relational SQL, or other technology-specific query languages.
- **Non-goals:**
  - No production relational/SQL provider, ORM integration, migration tooling, or legacy-database onboarding implementation in this mission.
  - No new external NuGet dependency, new package/project, package publish, version bump, or release work.
  - No redesign of write-model event-stream querying or persisted event/document formats; existing projection behaviour remains unchanged except for the bounded internal refactor needed to remove the obsolete public query scaffold.
  - No authorisation/permissions redesign, UI work, application host, or `IConfiguration`/appsettings binding; composition remains fluent.
  - No exactly-once, caching, offline, or cross-storage consistency semantics.
- **Non-negotiable constraints:**
  - The base query abstractions must be generic over returned model and key type and must not require `IView`; the derived/default abstraction for Cascade ESDM views is explicitly constrained to `IView` and `Guid`.
  - The existing unused querying scaffold may be replaced: `QueryActionAttribute`, Cosmos-specific public `QueryOperation`, `ScopedPageQuery`, `ScopedSingleQuery`, and the hard-coded query partition locator are not compatibility constraints. This is a bounded public API replacement authorised by this brief; unrelated public API remains stable.
  - Filter definitions remain simple records/types close to the view in consumer code. Their mapping to logical storage fields, operators, ordering, and scopes is defined fluently in a query configuration with high cohesion to the filter/view, normally in the same consumer assembly and namespace area.
  - Filter property names need not map one-to-one to storage fields. The fluent mapping must support at least equality, string containment, array containment, range predicates, parameterised regular-expression/pattern predicates, mapping one filter property to multiple storage fields with OR semantics, and explicit ordering/sort-key mapping.
  - Range and regex/pattern inputs are represented by typed filter values (for example range and pattern value types), not by requiring developers to hand-write provider query fragments.
  - The fluent configuration compiles to a provider-neutral query specification/AST. Read-model abstractions and query configuration must not emit Cosmos SQL, SQL text, or another provider query language.
  - The storage layer receives only the compiled query specification/AST, key, logical scopes, paging state, and ordering required for execution. It must not receive or reflect over the consumer filter/query types and must return storage models, not DTOs.
  - Logical scopes declared fluently must be resolved before storage execution into provider-consumable routing/scope metadata. Cosmos interprets scope as partition routing; future schema-based providers may interpret scope as table/schema routing or ordinary predicates without changing the query handler.
  - Optional translators may translate storage models to returned DTOs/models. Identity/default translation is required when the storage model is already the return model, and the Cosmos ESDM default must extract the projected view from its storage document.
  - Continuous-token paging and indexed/total-count paging remain distinct public shapes. Their differences are handled by focused paging/result strategies or factories rather than a growing central mode switch in the query handler.
  - Notification enrichment is explicit in composition and enabled by default for ESDM `IView` queries unless disabled; non-`IView` query models are plain unless notification enrichment is explicitly configured.
  - Single-row misses must have explicit, tested semantics: an ordinary missing row is represented as a null/absent result payload rather than an infrastructure exception, while storage/runtime failures still throw.
  - Cosmos query execution must parameterise values, preserve value types through the AST (including numeric, string, boolean, `Guid`, and range boundary types), and validate or whitelist configuration-supplied field identifiers. User-supplied filter values must never be concatenated into provider query text as executable query structure.
  - `netstandard2.1` compatibility is preserved in abstraction/shared assemblies; `CascadeEsdm.ReadModel` remains `net10.0`-only. Abstraction packages carry no implementation dependencies and the Cosmos infrastructure package must not depend on the read-model packages.

## 2. Conceptual plan [core]

- **Strategy:** Treat querying as four narrow pipelines rather than one storage-specific service: (1) cohesive fluent query configuration, (2) compilation into a provider-neutral specification/AST, (3) provider execution against storage models through a very small storage contract, and (4) translation/result construction. Keep technology-specific translation at the provider edge. Use the existing ESDM view/partition metadata to resolve logical scopes for projected views, while keeping the base query handler usable with arbitrary DTO/storage-model combinations. Deliver Cosmos continuous paging as the production provider path and prove indexed/total-count paging plus non-`IView`/`int`/`string` keys with focused in-memory or fake provider tests rather than a production SQL package.
- **Checkpoints:**
  1. Existing querying scaffold, package layering, paging contracts, and projection-store coupling are mapped; the replacement public surface is selected and recorded in the Continuity Pack with rejected alternatives.
  2. Provider-neutral specification/AST, typed filter values, low-level storage contract, and translator/result contracts compile in the correct assemblies without infrastructure dependency inversion violations.
  3. Fluent configuration and interpretation cover representative equality, text, array, range, regex, multi-field OR, ordering, continuous paging, indexed paging, and scoped single/page cases in unit tests.
  4. Query-handler orchestration is proven with fake storage for arbitrary models/keys and with the default projected-view translation path.
  5. Cosmos provider translation/execution is proven in isolation and then against manually seeded view documents in a Cosmos Testcontainer.
  6. Fluent bootstrapping, validation, notification defaults/opt-out, and third-party storage override points are proven by composition tests.
  7. Documentation, package READMEs, AI context, build, tests, and merge-readiness evidence are complete.
- **Slow-mode triggers / decision boundaries:**
  - Stop if satisfying the design requires a production SQL implementation, a new external dependency, a new package/project, or a dependency edge from shared/read abstractions to an infrastructure provider.
  - Stop if the only viable implementation requires the storage layer to know consumer filter/query types or requires read-model abstractions to emit provider-specific query text.
  - Stop if persisted event formats, projected view-document formats, projection behaviour, or message wire formats would change.
  - Stop if notification-group semantics cannot be preserved for projected `IView` queries without reworking SignalR/projection notification behaviour.
  - Stop if tenant/user scope semantics need a security redesign beyond consuming existing query-provided security context and existing `PartitionFormat` metadata.
  - Stop if indexed paging cannot be represented without a central mode switch or if Cosmos continuous paging cannot round-trip a continuation token.

## 3. Success criteria [core]

- **In scope:**
  - Replacement/refinement of the read-model query abstractions and related shared paging/query contracts needed for the approved design.
  - Provider-neutral query specification/AST, typed range/pattern filter values, fluent query configuration, interpretation/compilation, scope resolution, query-handler orchestration, translation, result factories/strategies, and validation.
  - Cosmos DB production query-provider support in `CascadeEsdm.Storage.CosmosDb`, including continuous paging and scoped single/page execution for the ESDM projected-view path.
  - Consistent `IServiceCollection`/Cascade fluent bootstrapping for query handlers, including validation and default notification enrichment for `IView` queries.
  - Focused internal refactoring necessary to remove the old Cosmos-specific query scaffold without changing projection behaviour.
  - Unit tests, composition/bootstrap tests, fake third-party-storage tests, and Cosmos Testcontainer integration tests using manually seeded simulated view documents.
  - Documentation updates in `README.md`, relevant `docs/`, package READMEs, and AI-context content.
- **Out of scope:**
  - Production PostgreSQL/SQL Server or other relational/document provider implementations.
  - Legacy schema discovery, table mapping automation, migrations, or adoption-specific legacy query configurations beyond proving extension points with fakes/test doubles.
  - Write-model event-stream query redesign and unrelated refactors of existing storage/container contracts.
  - Changes to projection event handling, projection partition calculation for writes, SignalR transport, or notification publication.
  - Authentication, claims, client-permission semantics, or tenant isolation redesign.
- **Acceptance properties** (prefer properties and invariants over examples):
  - AC-1: The public base query-handler abstractions are generic over returned model and key type, do not require `IView`, and can be implemented/resolved for representative `Guid`, `int`, and `string` keys; the derived default abstraction is explicitly `IView`/`Guid`.
  - AC-2: A developer can define a simple filter near a view and a cohesive fluent configuration that maps filter properties to logical storage fields without writing provider query text; covered operations include equality, string containment, array containment, typed ranges, typed parameterised regex/pattern matching, multi-field OR mapping, explicit ordering, and logical scopes.
  - AC-3: The compiled storage input is a provider-neutral specification/AST containing predicates, boolean composition, sort, paging, and resolved scopes; it contains no Cosmos SQL or other provider language and exposes no consumer filter/query type to storage.
  - AC-4: The low-level storage contract accepts the specification/key/scope/page request and returns storage models plus provider-neutral page metadata; it does not know the filter, DTO/result model, translator, or notification types.
  - AC-5: The query handler implements both modes of operation: single lookup by typed key and paged querying. Ordinary single-row misses return an explicit null/absent payload; runtime/storage failures propagate or are wrapped consistently with framework exception conventions.
  - AC-6: Storage-model translation is optional and composable: identity translation works when storage and return models are the same type, custom translators are honoured for third-party storage models, and the ESDM Cosmos default extracts the correct `IView` payload from its storage document.
  - AC-7: Continuous-token paging and indexed/total-count paging are both represented and tested as distinct public shapes. Continuous continuation tokens round-trip; indexed results expose total count, page count, page index, and page size. Query-handler orchestration does not use a central mode-switching method whose complexity grows per provider/paging kind.
  - AC-8: The Cosmos provider translates the AST into parameterised Cosmos queries, validates configuration-supplied field identifiers, preserves parameter types, applies resolved partition scope, ordering, filtering, and continuation-token paging, and performs scoped single lookup for the projected-view path.
  - AC-9: Query registration follows the package's consistent fluent `AddCascadeEsdm`/`WithReadModel` composition style, validates missing/invalid configuration and storage prerequisites with useful exceptions, supports explicit registration of model/filter/single-query/page-result types, allows notification opt-out, and enables notification enrichment by default for `IView` queries.
  - AC-10: A third-party storage extension point is proven by a fake/test implementation that uses non-`IView` DTOs and non-`Guid` keys while reusing the framework query-handler implementation; the fake receives only the compiled specification and returns storage models.
  - AC-11: Cosmos integration tests manually seed simulated view documents into a Testcontainer-backed view container and verify single lookup, unfiltered and filtered pages, range/regex/text/equality behaviour as applicable, ordering, scoped partitions, and continuation round-trips against real Cosmos execution.
  - AC-12: Bootstrapping and unit tests cover valid registration, missing configuration/storage/translator prerequisites, duplicate/invalid registration where meaningful, default/custom translation, paging strategies, notification defaults/opt-out, and validation failure messages.
  - AC-13: Existing projection and write-model tests remain green; any internal projection-store refactor needed by scaffold removal does not alter projected document shape, partition keys, row-location behaviour, or projection outcomes.
  - AC-14: Package layering remains clean: abstractions do not depend on implementations, the read model does not depend on Cosmos, the Cosmos package does not depend on the read model, and no new external dependency or package is introduced.
  - AC-15: Public querying usage, fluent configuration, bootstrapping, paging models, notification behaviour, Cosmos support, and third-party storage extension points are documented consistently in root/docs/package/AI-context documentation.
- **Preconditions:** feature branch from `develop`; clean working tree; baseline `dotnet build` and `dotnet test` state recorded before implementation.
- **Postconditions:** approved query abstractions and implementation are present; Cosmos querying works against seeded integration data; extension points are test-proven; documentation matches public behaviour; required runbook checks are green; no unrelated production behaviour changes are present.
- **Budgets:** no latency/cost budget specified. Engineering budget guidance: prefer the smallest cohesive implementation satisfying the acceptance properties and avoid speculative relational-provider implementation.

## 4. Curated context [core]

- **Touch set:**
  - Files / modules: `src/read/CascadeEsdm.ReadModel.Abstractions/Querying/**`, `src/read/CascadeEsdm.ReadModel.Abstractions/Views/**` (reference and bounded key/result compatibility only), `src/read/CascadeEsdm.ReadModel/Querying/**`, `src/read/CascadeEsdm.ReadModel/Composition/**`, `src/read/CascadeEsdm.ReadModel/ViewPartitionLocator.cs`, `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs` (bounded scaffold-decoupling only), `src/shared/CascadeEsdm.SharedKernel.Abstractions/Querying/**`, `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/**` (additive/bounded query-storage contracts only), `src/infrastructure/CascadeEsdm.Storage.CosmosDb/**`, `tests/CascadeEsdm.ReadModel.Tests/**`, `tests/CascadeEsdm.SharedKernel.UnitTests/**` where shared contracts need coverage, `tests/CascadeEsdm.WriteModel.Tests/UnitTests/Composition/CosmosStorageBuilderTests.cs` where Cosmos bootstrap coverage currently lives, `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/Environment/**` as reference for Testcontainers patterns, `docs/**`, `README.md`, `src/tools/CascadeEsdm.AIContext/ai-context/**`, package `docs/README.md` files in touched packages.
  - Domains: read-model, querying, projection-storage, paging, composition, cosmos-infrastructure, storage-abstraction, integration-testing, documentation
  - Change classes: public-api-change, public-api-replacement, implementation, storage-provider, test-coverage, docs
- **Key files / modules:**
  - Current query scaffold: `src/read/CascadeEsdm.ReadModel.Abstractions/Querying/{IQueryHandler.cs,ISingleQuery.cs,ISingleResult.cs,IScopedQuery.cs,IPartitionedQuery.cs,QueryActionAttribute.cs,QueryOperation.cs,ScopedPageQuery.cs,ScopedSingleQuery.cs,NotifyingPageResult.cs,NotifyingSingleResult.cs}`
  - Shared paging/storage contracts: `src/shared/CascadeEsdm.SharedKernel.Abstractions/Querying/**`, `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/{IPagedContainer.cs,IPartitionedContainer.cs,PartitionedPageQuery.cs,IViewContainerDefinition.cs}`
  - Read-model implementation and composition: `src/read/CascadeEsdm.ReadModel/Querying/{IQueryPartitionLocator.cs,QueryDefinition.cs}`, `src/read/CascadeEsdm.ReadModel/Composition/{ReadModelBuilderExtensions.cs,ProjectionBuilder.cs}`, `src/read/CascadeEsdm.ReadModel/ViewPartitionLocator.cs`, `src/read/CascadeEsdm.ReadModel/Projecting/{ViewDocument.cs,ViewProjectionStore.cs,ProjectionPartitionLocator.cs}`
  - Cosmos implementation/bootstrap: `src/infrastructure/CascadeEsdm.Storage.CosmosDb/{CosmosContainer.cs,CosmosStorageBuilder.cs,InfrastructureBuilderExtensions.cs,CosmosJsonNetSerializer.cs}`
  - Composition entry point: `src/shared/CascadeEsdm.SharedKernel/Composition/{ServiceCollectionExtensions.cs,CascadeBuilder.cs,ModelBuilder.cs,ReadModelBuilder.cs}`
  - Tests and fixtures: `tests/CascadeEsdm.ReadModel.Tests/UnitTests/Composition/ProjectionBuilderTests.cs`, `tests/CascadeEsdm.ReadModel.Tests/UnitTests/Projecting/ViewProjectionStoreTests.cs`, `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/Environment/{SharedContainerFixture.cs,IntegrationEnvironment.cs}`, `tests/CascadeEsdm.WriteModel.Tests/UnitTests/Composition/CosmosStorageBuilderTests.cs`
- **Architectural boundaries:** query/paging primitives belong in shared/read abstractions according to their reuse level; orchestration and fluent read-model composition belong in `CascadeEsdm.ReadModel`; Cosmos translation/execution belongs in `CascadeEsdm.Storage.CosmosDb`; neither read model nor abstractions may reference Cosmos; infrastructure must not reference read-model assemblies; consumer filters/configurations live in consumer/test-domain assemblies rather than framework assemblies.
- **Known gotchas:**
  - `IView.Id`, `IDocument.Id`, and existing partitioned-container point reads are currently `Guid`-based; generic-key support must not silently break the ESDM `Guid` default or pretend legacy models are projected `IView`s.
  - `QueryOperation` currently embeds Cosmos SQL syntax and is used internally by `ViewProjectionStore`; removing/replacing the public scaffold requires a bounded internal refactor without projection behaviour changes.
  - `PageQuery.Query` and `PartitionedPageQuery` have historically been abused as a raw provider-query transport for projection/event-stream internals. The new read-query pipeline must not repeat that leak; unrelated event-stream refactoring remains out of scope.
  - `IIndexedPageResult` currently has no model-generic page payload relationship and no implementation; continuous paging is Cosmos-oriented and incomplete in storage execution.
  - Cosmos continuation semantics are provider-specific. `CosmosDbContainer.GetPageAsync` currently loops all available pages in the iterator, which may defeat page-at-a-time continuation expectations; verify real behaviour in integration tests rather than assuming current code is correct.
  - Physical view partition keys are view-qualified using `[PartitionFormat]` plus `-<lowercase view type name>`; query scope resolution must match projection partitioning exactly for ESDM views.
  - `AuthenticatedContext` is currently carried by query scaffold types and is needed for tenant/user partition token resolution; replacing base classes must not lose a coherent way to supply it where a view requires it.
  - `CascadeEsdm.ReadModel` targets `net10.0` only, while shared/abstraction projects multi-target and must remain netstandard-compatible.
  - Cosmos integration tests need emulator certificate options and container setup patterns already present in write-model functional tests.
- **Mentorship Packs in scope:** `ase/missions/MB-0008/mentorship/MP-MB-0008.md` (sources: MP-cascade-core@4)
- **Mentorship rules relied on:** MP-cascade-core@4#R-1, R-2, R-3, R-4, R-5, R-7, R-8, R-9, R-10.
- **Workflow Runbook entry point:** WR-cascade-dotnet@4; mission runbook `none`.
- **Examples to follow:** `ViewProfileConfiguration<TView>` and `ProjectionBuilder` for cohesive fluent configuration/discovery and validation; `ReadModelBuilderExtensions` and `CosmosStorageBuilder` for fluent bootstrapping; `EventStreamReader` for continuation consumption patterns (without copying its raw-query leak); `SharedContainerFixture` and projection/listener integration tests for Testcontainers usage; existing xUnit/FluentAssertions/NSubstitute patterns in neighboring tests.
- **Data model notes:** projected Cosmos rows are currently stored as `ViewDocument` envelopes with nested `View`, `Type`, `Sources`, `Groups`, `PartitionKey`, and metadata. This mission must not change that persisted shape; integration data is manually seeded to simulate existing projections. Query filters map to logical fields and are translated by the provider, while type preservation matters for numeric/range and key predicates.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** small immutable AST/specification nodes; expression-based fluent configuration; compiled configuration rather than repeated reflection on every query; focused paging/result strategies or factories; optional translator interfaces; constructor validation; parameterised provider queries; explicit validation errors consistent with neighboring builders; xUnit + FluentAssertions with NSubstitute or Moq consistent with neighboring tests.
- **Areas to avoid:** provider query fragments in filter types, query configuration, ASTs, or read-model abstractions; storage reflection over consumer filter types; central provider/paging `switch` growth in the query handler; raw string interpolation of user-controlled values into query structure; broad reflection scanning without validation; unnecessary abstraction layers that duplicate the same responsibility; production relational-provider implementation disguised as a test double.
- **Do-not-touch APIs:** write-model command/event contracts, event-stream reader/writer behaviour, projection listener/message settlement behaviour, `IViewProjector<TView>` projection semantics, SignalR notification publication, persisted `EventDocument`/`ViewDocument` shapes, and unrelated public composition APIs.
- **Compatibility constraints:** existing ESDM projected views remain `IView`/`Guid`; current projection composition and partitioning behaviour remain compatible. The querying scaffold replacement is intentional and bounded to the unused query surface listed in §1. Existing consumers must be able to compose projections without adopting querying.
- **Security constraints:** provider queries must parameterise values; field/table/scope identifiers originate only from trusted configuration and must be validated or whitelisted before use in provider query structure; regex patterns are values rather than executable query fragments; no secrets in source or tests beyond existing emulator/test connection-string patterns; tenant/user handling is limited to existing security-context partition/scope semantics.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Compile-time/unit tests resolving or implementing query abstractions with `Guid`, `int`, and `string` keys and non-`IView` models | Test names/results and public API diff summary |
| AC-2 | Unit tests for fluent configuration and AST compilation covering every listed operation | Test names/results plus representative fixture configuration |
| AC-3 | Unit tests inspecting the object passed to fake storage; static review that no provider SQL type/string construction exists in abstractions | Test names/results and diff/file references |
| AC-4 | Contract/unit tests of the low-level storage interface using fake storage models | Test names/results and interface references |
| AC-5 | Unit tests for single hit, single miss, page execution, and storage failure propagation | Test names/results |
| AC-6 | Unit tests for identity, custom, and default projected-view translation | Test names/results |
| AC-7 | Unit tests for continuous and indexed strategies/factories plus continuation round-trip | Test names/results |
| AC-8 | Cosmos translation unit tests and integration assertions for parameterisation, filtering, ordering, scope, continuation, and single lookup | Test names/results; captured query shape where practical |
| AC-9 | Composition/bootstrap unit tests for valid/invalid registration, defaults, opt-out, and validation messages | Test names/results |
| AC-10 | Fake third-party storage tests with non-`IView` DTOs and `int`/`string` keys | Test names/results |
| AC-11 | Cosmos Testcontainer integration tests using manually seeded simulated view documents | Integration test names/results and seeding approach |
| AC-12 | Composition/unit test matrix for prerequisites, translation, paging, notification, and validation | Test names/results |
| AC-13 | Existing read/projection/write test suite and focused `ViewProjectionStore` regression tests | Full or scoped test summary plus diff explanation |
| AC-14 | Inspect csproj/package graph and run package-graph check if project files change | Dependency diff summary and C-3 output when applicable |
| AC-15 | Review documentation diffs and examples against implemented API | Documentation diff summary |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 and C-2 at S-3; C-3 if csproj/packaging files change; C-4 at S-4 because the brief is high risk.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact public/internal names and generic arity within the approved surface: query specification/AST nodes, typed range/pattern values, fluent configuration builder, low-level storage contract, translators, result factories/strategies, composition builder/extension names, and concrete indexed/continuous result types.
  - Exact fluent syntax for mapping filter properties, multi-field OR, scopes, ordering, paging kind inference/validation, notification opt-out, and custom translator registration, provided the acceptance properties remain satisfied.
  - Whether missing single-row results are represented by nullable `Result` annotations or an equivalent explicit absent-result shape, provided the semantics are public, consistent, and tested.
  - Internal implementation details, caching of compiled configuration, expression compilation, validation ordering, test-double design, fixture type names, and Cosmos test-data seeding helpers.
  - Whether existing obsolete scaffold types are removed outright or retained only as thin obsolete forwarding aliases where technically useful, provided no Cosmos-specific query-language API remains in read-model abstractions and the replacement remains coherent.
  - Test placement within existing test projects and whether indexed/fake provider coverage lives in read-model or shared-kernel test projects.
- **Must escalate** (decision → target role):
  - Persisted or wire format change, including projected `ViewDocument` shape, event serialization, or partition-key format changes → Tim Genge (T-1)
  - Public package API or namespace change beyond the querying surface and bounded paging/storage contracts approved here → Tim Genge (T-2)
  - New external NuGet dependency or production relational/SQL provider implementation → Tim Genge (T-3)
  - Scope, touch-set, acceptance-property, or conceptual-plan changes, including a need to redesign write-model event-stream querying → Tim Genge (T-4)
  - Security-relevant changes to authentication, claims, tenant isolation, client permissions, or tenant/user scope semantics → Tim Genge (T-5)
  - Dependency-direction violation, inability to preserve notification semantics, or inability to support scoped Cosmos querying without violating the abstraction boundaries → Tim Genge
- **Forbidden actions:** publishing packages, version bumps, force-push/history rewrite, committing secrets, adding production SQL provider code, adding a new package/project, adding `IConfiguration` binding, concatenating user-controlled filter values into executable query structure, changing persisted formats, refactoring write-model event-stream querying, weakening or deleting meaningful existing tests, and using reflection over consumer filter types inside storage providers.
- **Stop conditions:** any T-n trigger; the design cannot satisfy generic keys without violating package layering; Cosmos continuation/integration behaviour contradicts the intended page-at-a-time model; indexed/continuous paging cannot remain distinct without unacceptable public API complexity; tests cannot be made green after reasonable effort; or implementation requires forbidden production SQL/write-model redesign.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 plus the mission-specific dependency-direction, notification-semantics, and scope-semantics escalations listed above.
- **Acceptable risk thresholds:** brief risk tier `high` because the unused querying scaffold is public API being deliberately replaced and paging/storage contracts may change. Reversible naming/internal implementation decisions may be made and recorded in the Continuity Pack; externally visible semantics and compatibility boundaries require explicit owner approval through the brief or consultation.

## 8. Version management [core]

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-22 | Initial | — |
