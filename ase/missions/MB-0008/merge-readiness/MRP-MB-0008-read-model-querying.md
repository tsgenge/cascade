---
id: MRP-MB-0008
title: Read model querying — storage-neutral query handlers
mission: MB-0008@2
runbook: WR-cascade-dotnet@4
mission_runbook: none
mentorship: MP-MB-0008@2
mentorship_packs:
  - MP-cascade-core@4
resolutions:
  - RR-MB-0008-01
readiness: code-complete
branch: mb-0008-read-model-querying
reviewed_commit: f86585d1c83fd5388f442b9067cba5866cfdcd76
pr: none (local branch only)
risk_tier: high
created: 2026-12-22
review_outcome: pending
review_resolution: none
---

# MRP-MB-0008: Read model querying — storage-neutral query handlers

## Summary [core]

Code-complete: all 16 acceptance properties have passing local evidence on implementation commit `f86585d1c83fd5388f442b9067cba5866cfdcd76`. The obsolete POC query scaffold has been deliberately replaced with a `Guid`-keyed typed-AST query pipeline, fluent expression configuration, provider-neutral orchestration/composition, Cosmos continuous paging, SQL Server 2025 indexed paging, provider-owned projection persistence, and shared logical scope/notification-group resolution. The Cosmos persisted-view serialization contradiction was resolved through active RR-MB-0008-01 using provider-internal typed documents and the owner-directed Cosmos serializer configuration; stable envelope shape is preserved while concrete view properties are additive and backward-readable.

Final gates are green: C-1 Release build has 0 warnings/0 errors; C-2 passes 794/794 tests (Contracts 127, EventExtractor 100, SharedKernel 13, ReadModel 261, WriteModel 293); high-risk C-4 `build-local.ps1` passes restore, the same 794 tests, and all 18 scripted package pack steps. Cosmos and SQL Server provider nuspecs were inspected after the final pack. The branch is local only; no package publish, push, or PR was performed.

Decision needed: repo-owner judgment of `accept`, `changes required`, or `reject`. Particular review attention is requested for the deliberate POC public API removals, the RR-authorised additive Cosmos view payload correction, the new SQL Server package/dependency surface, and the `Testcontainers.MsSql` package-name interpretation documented below.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| f86585d1c83fd5388f442b9067cba5866cfdcd76 | pending | pending | pending | none | awaiting explicit repo-owner merge-readiness judgment |

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: base query abstractions support non-`IView` returned models with `Guid` keys; ESDM surface constrains to `IView`; no non-`Guid` query-key surface; non-friend consumer works without internals | Public API diff plus non-friend composition/consumer tests | `ISingleQuery.Id` is `Guid`; `IQueryHandler<TModel,TFilter,TQuery,TPageResult>` has no `IView` constraint while `IViewQueryHandler` does. `MonsterQuery`, `MonsterFilter`, custom row/DTO, adapter, and configuration live in non-friend `CascadeEsdm.OtherTestDomain`. `OtherTestDomainConsumerTests`: `NonFriendConsumer_WhenComposed_QueriesAndTranslatesCustomStorageModel`, `WhenContinuouslyPaging_UsesOpaqueTokensAndRejectsForeignTokens`, `WhenSingleMisses_CarriesCustomNotificationGroupWithNullPayload`, `WhenSingleHits_TranslatesStorageRowToDto`. API diff shows no replacement non-`Guid` key surface | pass |
| AC-2: fluent configuration covers every required operator and §5 semantics | Focused configuration/AST unit matrix | `QueryConfigurationTests` covers missing/duplicate/incompatible mappings, null omission, non-null defaults, AND across properties, OR within one filter property, typed equality/string/array/range/pattern values, open/inverted ranges, ordering/tie-breakers, empty containment rejection, null comparison rejection, and invalid page requests. `MonsterQueryConfiguration` is a representative consumer configuration | pass |
| AC-3: AST has typed predicates/structure/sort/paging/scope input, no provider text or consumer filter/query type; typed values survive compilation | AST inspection tests and interface/source review | `Compile_WhenAllPredicateKindsConfigured_PreservesTypedRuntimeValues` preserves string, numeric range, array element, and pattern object identity/types; other tests preserve `false`, `Guid`, ordering, and nested `AndQueryPredicate`/`OrQueryPredicate`. `CompiledQuery` contains only model type, key path, predicate tree, and ordering. `IQueryStorage` receives AST/scope/page request and no consumer types. Abstractions contain no Cosmos SQL or SQL text | pass |
| AC-4: low-level storage/projection contracts are provider-neutral; physical Cosmos/SQL representations are provider-internal; ReadModel has no provider dependency | Type placement and dependency inspection | `IQueryStorage<TStorageModel>` and `IViewProjectionPersistence<TView>` are in read abstractions and use provider-neutral types. `CosmosViewDocument<TView>`, `CosmosQueryStorage`, translators, SQL schema/row persistence are internal to provider assemblies. `CascadeEsdm.ReadModel.csproj` references only shared/read abstractions; provider csproj direction is provider → read abstractions/shared kernel | pass |
| AC-5: hit/miss/page/invalid-request/failure semantics are consistent; misses are absent and failures do not masquerade as misses | Handler unit matrix plus both provider conformance suites | `QueryHandlerTests` cover hit, miss with retained notification group, capability rejection before execution, invalid dual/no paging shape, logical key/scope passing, and storage-failure propagation for single/page. `Provider_WhenProjectionRowsSaved_SupportsSingleHitAndMiss`, `Provider_WhenScopeDoesNotMatch_ReturnsNoRowsOrSingleResult`, and paging conformance run against both Cosmos and SQL Server | pass |
| AC-6: identity/custom translators work; built-in adapters materialise correct projected `TView` without read-model knowledge of physical representations | Non-friend fake adapter tests plus provider integration tests | `NonFriendConsumer_WhenComposed_QueriesAndTranslatesCustomStorageModel` and `WhenSingleHits_TranslatesStorageRowToDto` prove custom storage-model translation; identity translation is exercised by normal view registrations. `Provider_MaterialisesProjectionGeneratedViewMetadata` and query-handler integration tests materialise projected views from Cosmos documents and SQL JSON rows | pass |
| AC-7: continuous/indexed paging contracts, counts, terminal/invalid token behavior, out-of-range metadata, and capability rejection | Shared conformance test plus handler tests | `Provider_WhenPaging_ReturnsDeterministicPagesAndTerminalMetadata` verifies SQL total count 4, zero-based pages, out-of-range empty page with unchanged count, Cosmos two-page continuation round trip with null terminal token, and foreign-token `QueryValidationException`. `QueryHandlerTests` verify unsupported continuous/indexed combinations throw `QueryCapabilityException` before execution; page request constructors reject non-positive size/negative index | pass |
| AC-8: Cosmos translates all operators with typed parameters/validated paths/one scope/ordering/scoped lookup; public page uses requested positive `MaxItemCount` and at most one `ReadNextAsync` | Cosmos translator unit tests, Cosmos integration tests, implementation inspection | `CosmosQueryTranslatorTests` cover parameterised model/scope/values, case-insensitive containment, array containment, regex modifiers, AND/OR structure, camelCase acronym paths, invalid range type/path/ordering. `CosmosQueryStorage.GetContinuousPageAsync` sets `MaxItemCount = page.PageSize` and calls `ReadNextAsync` once; no draining/inflation remains in the new query path. Cosmos integration suite passes all shared operators and paging against the emulator | pass |
| AC-9: SQL Server 2025 translates all operators with typed parameters/whitelisted identifiers/one scope/indexed counts; regex uses compatibility 170; strings do not depend on ambient collation | SQL translator unit tests, SQL Server 2025 integration tests, initializer/fixture inspection | `SqlServerQueryTranslatorTests` cover typed parameters/no value concatenation, logical-key JSON predicates, explicit case-sensitive/insensitive collations, `OPENJSON` array containment, typed ordering/overflow-safe offsets, camelCase paths, invalid range type/path/ordering. `SqlServer2025ContainerFixture` uses `mcr.microsoft.com/mssql/server:2025-latest` and sets compatibility level 170; `SqlServerSchemaInitializer` rejects lower levels. SQL integration suite passes shared operators, regex, scope, and indexed paging | pass |
| AC-10: composition registers required types/capabilities/translators/notification options and rejects missing/duplicate/invalid/cross-scope/unsupported configurations before execution; custom overrides supported | Composition/bootstrap unit matrix | `QueryingBuilderTests` cover valid non-view and view registrations, duplicate model/filter registration, no paging shape, non-view notification resolver requirements, notification/result-shape mismatches, custom extension use, and view specialisation resolution. Handler tests add provider capability rejection before execution. Default factories/resolvers and custom factory/translator/scope/notification hooks are implemented in `QueryDefaults`/registration builders | pass |
| AC-11: query/projection produce same notification group for same view/scope on both providers across static/explicit/tenant/user cases; misses retain group; non-`IView` enrichment requires custom resolver | Shared resolver/equality tests, query tests, full regression suite | `QueryProjectionScopeEqualityTests` verifies equality and exact deterministic values for static, explicit, tenant, and user token cases; `ProjectionScopeResolverTests` covers token substitution and invariant lowercase view suffixing. `QueryHandlerTests` verify miss group retention. `QueryingBuilderTests` verify non-`IView` custom-resolver enforcement. `Projection<TView>` exposes `NotificationGroup`; `SignalRViewNotifier` consumes it directly. Full read/write suite passes | pass |
| AC-12: shared provider-conformance integration tests run against Cosmos and SQL Server Testcontainers using projection-generated seeds | Dual-provider functional suite | `ProjectionSeedHarness` seeds both providers through real composed projection pipelines/provider persistence. The shared `ProviderQueryConformanceTests` implementation runs as both `CosmosQueryStorageIntegrationTests` and `SqlServerQueryStorageIntegrationTests`; both passed in final C-2/C-4. Coverage includes hit/miss, unfiltered/filtered pages, all required operators, mixed case, defaults, multi-field OR, ordering, scope, alternate logical keys, continuation/indexed paging as supported, invalid token, and materialisation metadata | pass |
| AC-13: fake third-party adapter in non-friend OtherTestDomain reuses base handler with non-`IView` DTOs, `Guid` keys, custom storage models, translation, AST/scope/page-only input | Non-friend fixture inspection and tests | `tests/CascadeEsdm.OtherTestDomain/Reading/Monsters` contains the DTO/filter/query/configuration/custom storage row/adapter entirely outside friend access. `OtherTestDomainConsumerTests` passed and the project compiles without framework internals. Public API diff confirms the required contracts are public | pass |
| AC-14: projection composition no longer exposes query-owned `QueryOperation`; projection outcomes/row location/caches remain; golden Cosmos JSON compatibility and existing suites green | Golden comparison, projection persistence regressions, full suite | Public projection row-location types now use `ProjectionRowOperation`; query-owned `QueryOperation` is removed. `ViewProjectionStoreTests`/projection builder tests pass. Cosmos golden comparison reports stable `id`, `partitionKey`, `type`, `created`, `sources`, `groups`, `_etag`, `_ts`, envelope keys, and base view values match; concrete `name`/`tags` are additive under RR-MB-0008-01 with no `$type`. Provider persistence regression tests cover source accumulation, delete payload, case-insensitive containment legacy semantics, array/equality location, and created-metadata preservation. Full read/write/SignalR-related existing suites pass 794/794 | pass |
| AC-15: exactly one production package added; solution/build/pack ordering correct; dependency allowlist respected; C-3/C-4 pass | Solution/csproj/script inspection, dependency diff, package/nuspec inspection, C-4 | Only `CascadeEsdm.Storage.SqlServer` was added as a production project/package and is present in `Cascade.Esdm.slnx`, `build-local.ps1`, and `publish-packages.yml`. C-4 exits 0 and creates `CascadeEsdm.Storage.SqlServer.1.0.0-mb0008.nupkg`. Provider nuspecs are correct; Cosmos includes required `System.Text.Json` 11.0.1. Dependency details/disclosures are in §4 | pass |
| AC-16: root/docs/package/AI-context documentation matches implemented behavior | Documentation diff review and package content spot-check | New `docs/Querying.md` documents model/filter/query shapes, fluent configuration, filter semantics, paging/capabilities, validation, provider requirements, extension points, SQL Server 2025 compatibility 170, and non-`IView` customisation. Root README, Cosmos README, new SQL Server README, and AI-context `cascade-esdm.md` were updated; final AIContext package contains the querying guidance | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build Cascade.Esdm.slnx -c Release --no-restore` | Pass: 0 warnings, 0 errors | `artifacts/mb-0008-entry/final-c1-build.log` |
| C-2 | `dotnet test Cascade.Esdm.slnx -c Release --no-build` | Pass: 794/794 — Contracts 127, EventExtractor 100, SharedKernel 13, ReadModel 261, WriteModel 293 | `artifacts/mb-0008-entry/final-c2-tests.log` |
| C-3/package-reference pack path | exercised through the scripted packing phase of C-4; earlier `-SkipTests` evidence also exists | Pass: package-reference compilation/pack completed for every scripted project | `artifacts/mb-0008-entry/final-c4-build-local.log`; `artifacts/mb-0008-entry/c3-build-local-skiptests.log` |
| C-4 | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./build-local.ps1 -Version 1.0.0-mb0008` | Pass: restore, 794 tests, all 18 scripted pack steps, exit 0 | `artifacts/mb-0008-entry/final-c4-build-local.log` |
| Focused query validation | `dotnet test tests/CascadeEsdm.ReadModel.Tests/CascadeEsdm.ReadModel.Tests.csproj -c Release --filter FullyQualifiedName~QueryConfigurationTests` | Pass: 23/23 | `artifacts/mb-0008-entry/focused-query-validation-tests.log` |
| Focused projection persistence | `dotnet test tests/CascadeEsdm.ReadModel.Tests/CascadeEsdm.ReadModel.Tests.csproj -c Release --filter FullyQualifiedName~ProjectionPersistenceIntegrationTests` | Pass: 12/12 against Cosmos and SQL Server containers | `artifacts/mb-0008-entry/focused-persistence-regression-tests.log` |
| Provider nuspec inspection | `unzip -p` final Cosmos/SQL Server nupkgs and extract dependency groups | Pass: Cosmos includes `System.Text.Json`; SQL Server includes `Microsoft.Data.SqlClient` and netstandard-only `System.Text.Json` | `artifacts/mb-0008-entry/provider-nuspecs.txt` |
| Public API diff | baseline/current source public API inventory comparison | Deliberate additive replacement plus approved POC removals; no non-`Guid` replacement key surface | `artifacts/mb-0008-entry/public-api-diff.txt` |
| Dependency diff | baseline/current `dotnet list package --include-transitive` plus csproj references | Only approved package identities/direct-reference changes described in §4 | `artifacts/mb-0008-entry/dependency-baseline.txt`; `artifacts/mb-0008-entry/dependency-current.txt` |
| Cosmos golden comparison | deterministic before/after document comparison | Stable envelope match; additive concrete view keys authorised; no `$type`; no removed keys | `artifacts/mb-0008-entry/cosmos-viewdocument-golden-comparison.txt` |

- **New tests added:** query configuration/AST matrix; query-handler orchestration/capability/failure matrix; composition matrix; Cosmos and SQL Server translator matrices; non-friend consumer/fake adapter tests; projection/query scope equality tests; Cosmos serialization regression tests; provider projection-persistence integration tests; shared Cosmos/SQL Server conformance suites; query-handler integration tests.
- **Edge and failure cases covered:** null omission and non-null defaults; empty equality vs invalid empty containment; inverted/open ranges; unsupported regex constructs; invalid paths/ordering/value types; duplicate/missing configuration; both/neither paging shapes; negative/zero paging; invalid continuation tokens; unsupported provider capabilities; storage failure propagation; single misses; custom non-`IView` notification requirements; case-sensitive equality vs case-insensitive containment; typed numeric/boolean/`Guid` parameters; out-of-range indexed pages; terminal continuation tokens; alternate logical keys; created-metadata preservation; source accumulation; projection delete payloads; compatibility-level enforcement.
- **Relevant logs:** `artifacts/mb-0008-entry/final-c1-build.log`, `final-c2-tests.log`, `final-c4-build-local.log`, `provider-nuspecs.txt`, `cosmos-viewdocument-golden-comparison.txt`, focused logs, baseline/current API/dependency inventories.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** final Release compiler output is zero-warning/zero-error; `git diff --check` was clean before commit.
- **Complexity signals:** provider-neutral AST nodes are small immutable records; provider translation is isolated at the provider edge; orchestration has one continuous path and one indexed path; projection persistence is behind narrow provider contracts.
- **Change coherence:** touch set matches MB-0008: query abstractions/orchestration/composition, Cosmos provider, one new SQL Server provider, projection persistence/scope decoupling, shared paging, non-friend test fixtures, test infrastructure, docs, packaging metadata. No write-model command/event contract or message wire-format change was made.
- **Style adherence:** file-scoped namespaces, constructor validation, internal implementations behind public abstractions, xUnit + FluentAssertions/NSubstitute neighboring patterns, package README/icon layout matching existing infrastructure packages.
- **Deliberate public API removals:** `IPartitionedQuery`, `IScopedQuery`, `QueryOperation`, `QueryActionAttribute`, `ScopedPageQuery`, `ScopedSingleQuery`, generic `ISingleQuery<TKey>`, `ViewDocument` in ReadModel, `IProjectionPartitionLocator`, `IQueryPartitionLocator`, and hard-coded query definitions/locators were removed or replaced as explicitly authorised by MB-0008 §5. These are POC surface replacements, not accidental breakage.

## 4. Rationale, trade-offs, and dependency disclosures [core]

- **What was done:** implemented cohesive fluent configuration and typed AST compilation; added provider-neutral low-level storage/projection contracts; implemented Cosmos continuous querying and SQL Server 2025 indexed querying; moved physical persistence into providers; decoupled projection row-location operations from querying; unified logical scope/notification-group derivation; corrected Cosmos page execution; built dual-provider conformance evidence from projection-generated seeds.
- **Why this approach:** it satisfies both production providers without leaking provider text or physical representations into read-model orchestration, and it proves the SPI through real containers plus a non-friend consumer instead of fake-only claims.
- **CRP resolution:** CRP-MB-0008-01 found that the baseline interface-typed Cosmos document omitted concrete view properties and could not deserialize `IView`. Tim Genge directed use of `DefaultSerialisationSettings.UsingTypeQualifiedName` through `CosmosJsonNetSerializer` during bootstrap. RR-MB-0008-01 records the faithful narrow implementation: provider-internal `CosmosViewDocument<TView>` gives a static concrete type for round-tripping, the Cosmos bootstrap serializer defaults to the owner-directed settings, envelope shape remains stable, old rows remain readable, concrete properties are additive, and no `$type` discriminator is introduced.
- **System.Text.Json packaging correction:** Cosmos tests initially failed with `FileNotFoundException: System.Text.Json, Version=11.0.0.0`; inspection showed the packed Cosmos nuspec omitted the dependency. `System.Text.Json` 11.0.1 is now a direct Cosmos package dependency, and the final packed nuspec proves it is present. This is not a new external package identity in the repository; it already existed in the baseline dependency graph for netstandard2.1 projects.
- **Approved dependency interpretation:** the brief names `Testcontainers.SqlServer`, but the actual SQL Server Testcontainers package identity is `Testcontainers.MsSql` 4.17.0. That package implements the approved SQL Server Testcontainer intent and is already present transitively in the baseline through the Service Bus emulator graph; MB-0008 makes it direct in ReadModel tests. `Testcontainers.CosmosDb` was already direct in WriteModel tests and is now also direct in ReadModel tests. `Microsoft.Data.SqlClient` 7.1.2 is the only wholly new external package identity; its transitive SqlClient extensions/SNI packages are consequences of the approved package, not independent additions.
- **Late validation hardening:** null manual comparison values and empty string containment now throw `QueryValidationException`, and focused paging constructor validation is covered. Empty string equality remains a valid supplied value as required; the restriction applies only to containment because empty containment would match every row and provide no useful selective predicate.
- **Alternatives rejected:** preserving the raw Cosmos/query-attribute scaffold, independent provider handlers, arbitrary key types, fake-only provider proof, cross-partition fan-out, hand-seeded documents, exact lossy Cosmos JSON, iterator draining/page inflation, and doing nothing. Rationale is carried in CP-MB-0008.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Baseline build/tests, public API, package graph, Cosmos golden JSON, notification values, rejected alternatives recorded | yes | none | entry evidence in `artifacts/mb-0008-entry` and CP |
| 2. `Guid` abstractions, typed AST, provider/projection contracts, logical scope/result shapes compile; non-friend consumer uses them | yes | none | checkpoint evidence in final build and non-friend tests |
| 3. Vertical slice with projection-generated seed data, single hit/miss, unfiltered page, notification scope on both providers | yes | none | integrated into shared conformance/handler tests |
| 4. Fluent configuration/AST unit matrix | yes | empty containment explicitly invalidated as unsupported empty-input behavior | MB-0008 §5 permits unsupported empty-input operations to fail validation |
| 5. Cosmos continuous and SQL indexed paging pass shared paging tests; projection loading deliberately aggregates without public-query draining | yes | none | shared conformance and provider implementations |
| 6. Projection storage decoupled; notification groups and Cosmos JSON regression evidence | yes | concrete Cosmos view payload is additive rather than byte-identical lossy JSON | RR-MB-0008-01 |
| 7. Composition/capability/non-`IView` extension tests, full dual-provider integration, existing suites green | yes | none | final 794/794 |
| 8. Documentation, public API/dependency diffs, package build, AI context, merge-readiness evidence complete | yes | literal `Testcontainers.SqlServer` package name interpreted as actual `Testcontainers.MsSql` module | disclosed in §4 |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Baseline Cosmos interface-typed document serialization repro | Failed as expected: concrete properties omitted and interface deserialization impossible | custom properties absent; no `$type`; interface deserialization failure | `artifacts/mb-0008-entry/viewdocument-serialization-repro.txt` |
| Cosmos typed additive document serialization under RR | Passed | concrete properties round-trip; old-shape rows readable; no `$type` | `CosmosViewDocumentSerializationTests` |
| Cosmos emulator conformance without explicit netstandard `System.Text.Json` dependency | Failed initially | 32 Cosmos tests with `FileNotFoundException: System.Text.Json, Version=11.0.0.0` | fixed in `CascadeEsdm.Storage.CosmosDb.csproj`; final nuspec proof |
| SQL Server 2025 Testcontainer with compatibility level 170 | Passed | shared regex/indexed paging suite green | `SqlServer2025ContainerFixture`; final C-2/C-4 |
| Hand-written query fixtures as primary conformance seeds | Rejected | would not prove production projection persistence/output shape | `ProjectionSeedHarness` used instead |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: build-log
    pointer: artifacts/mb-0008-entry/final-c1-build.log
    access: internal
  - id: E-2
    type: test-run
    pointer: artifacts/mb-0008-entry/final-c2-tests.log
    access: internal
  - id: E-3
    type: package-pipeline
    pointer: artifacts/mb-0008-entry/final-c4-build-local.log
    access: internal
  - id: E-4
    type: package-metadata
    pointer: artifacts/mb-0008-entry/provider-nuspecs.txt
    access: internal
  - id: E-5
    type: api-diff
    pointer: artifacts/mb-0008-entry/public-api-diff.txt
    access: internal
  - id: E-6
    type: dependency-inventory
    pointer: artifacts/mb-0008-entry/dependency-current.txt
    access: internal
  - id: E-7
    type: serialization-comparison
    pointer: artifacts/mb-0008-entry/cosmos-viewdocument-golden-comparison.txt
    access: internal
  - id: E-8
    type: test-run
    pointer: artifacts/mb-0008-entry/focused-query-validation-tests.log
    access: internal
  - id: E-9
    type: test-run
    pointer: artifacts/mb-0008-entry/focused-persistence-regression-tests.log
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0008@2
- **Workflow Runbook:** WR-cascade-dotnet@4
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0008@2, derived from MP-cascade-core@4
- **Resolution Records:** RR-MB-0008-01
- **Consultation Request Packs raised:** CRP-MB-0008-01, resolved
- **Implementation commit:** `f86585d1c83fd5388f442b9067cba5866cfdcd76`
- **Key tool outputs / logs / traces:** final C-1/C-2/C-4 logs, provider nuspec extraction, public API/dependency inventories, Cosmos golden comparison, focused query/persistence test logs under ignored `artifacts/mb-0008-entry/`

## 9. Risk and rollout plan [core]

- **Blast radius:** broad read-query public surface replacement; Cosmos projection persistence/query execution; new SQL Server provider; projection composition row-location contracts; logical notification-group source; package graph.
- **Backward compatibility:** external POC query-consumer compatibility is intentionally not preserved because the brief authorises replacement. Projection/event/message wire formats are unchanged. Cosmos stable document envelope semantics are preserved; concrete view properties are additive and old rows remain readable under RR-MB-0008-01. Existing notification-group deterministic values are preserved by scope equality tests. `ClientPermissions` remains an untouched stub.
- **Rollout steps:** review the diff and this MRP; if accepted, record acceptance, close the mission artifacts, push/open PR if desired, allow PR validation to run, and merge through the normal repository process. No data migration or package publish is part of this mission.
- **Rollback plan:** revert implementation commit `f86585d1c83fd5388f442b9067cba5866cfdcd76` and the merge-readiness artifact commit if regression is discovered before merge. After merge, rollback requires owner direction because the POC query surface replacement is broad.
- **Open risks:** no unresolved technical blockers. Residual review risk is deliberate: the owner must consciously accept the POC API removals, additive Cosmos payload correction, new production package/dependency surface, and the `Testcontainers.MsSql` package-name interpretation.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets were added. Test logs may contain emulator-only SQL/Cosmos/Service Bus connection strings generated by Testcontainers.
- **Data-handling constraints:** no production data or migration is involved. SQL Server schema creation is isolated to the configured database and owned private `[cascade_read]` schema.
- **Retention expectations:** ASE artifacts remain in repo; command-output logs are local ignored evidence and can be regenerated using the commands above. Final `.nupkg` artifacts are local ignored evidence and must not be published under this mission.

## 11. Integration readiness and timing [extend]

- **Dependencies:** `Microsoft.Data.SqlClient` 7.1.2 in the SQL Server provider; direct test references to `Testcontainers.CosmosDb`/`Testcontainers.MsSql`; direct `System.Text.Json` references where netstandard packaging/runtime requires it. No ORM, migration framework, or additional production dependency.
- **Compatibility notes:** SQL Server read-model querying requires SQL Server 2025/database compatibility level 170 or higher. Cosmos continuous paging uses provider-opaque continuation tokens. Scope routing is not authorisation.
- **Recommended sequencing:** review/merge independently after owner judgment. PR CI should be used as final independent confirmation if the branch is pushed, but it is not a substitute for the completed local high-risk C-4 evidence.
- **Flags:** none.
