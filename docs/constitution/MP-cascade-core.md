---
id: MP-cascade-core
title: Cascade ESDM repo — cross-cutting conventions
scope: cross-cutting
applies_to: all
summary: How the Cascade ESDM .NET solution is structured, built, tested, and packaged; global invariants for any change.
parent: none
version: 5
status: active
owner: Tim Genge
---

# MP-cascade-core: Cascade ESDM repo — cross-cutting conventions

Rules are tagged `[invariant]` (must hold) or `[preference]` (guides trade-offs). Every rule has an ID (`R-n`) that is stable across versions; never reuse a retired ID. Cite a rule as `MP-cascade-core@<version>#R-n` and a section as `MP-cascade-core@<version>§n`.

## 1. Map [core]

- **System overview:** Cascade ESDM is an event-sourcing/CQRS framework shipped as a set of NuGet packages. Solution `Cascade.Esdm.slnx`.
- **Architecture map / key modules and boundaries:**
  - `src/contracts/` — `CascadeEsdm.Contracts` (dependency-free event/command contracts: envelopes, value objects, security context, serialisation)
  - `src/shared/` — `CascadeEsdm.SharedKernel.Abstractions` (core interfaces: aggregates, storage/messaging/querying contracts) and `CascadeEsdm.SharedKernel` (implementation: composition, serialisation helpers, security)
  - `src/write/` — `CascadeEsdm.WriteModel.Abstractions` (commands, command handling contracts) and `CascadeEsdm.WriteModel`
  - `src/read/` — `CascadeEsdm.ReadModel.Abstractions` and `CascadeEsdm.ReadModel` (projections)
  - `src/infrastructure/` — CosmosDb, Azure Service Bus messaging, storage, logging, SignalR, distributed locks
  - `src/tools/` — EventExtractor, AIContext, Testing
  - `tests/` — one test project per area plus `TestDomain`/`OtherTestDomain` fixture domains
- **UI surfaces:** none (class libraries only).
- **Tech stack:** .NET, multi-targeted `netstandard2.1;net10.0` (`Directory.Build.props`; `CascadeEsdm.ReadModel` targets `net10.0` only), `System.Text.Json`, xUnit + FluentAssertions + NSubstitute/Moq.
- **Agent role here:** implement approved Mission Briefs inside their autonomy envelope; escalate on runbook triggers.

## 2. Engineering intent [core]

- **Goals:** publishable, loosely-coupled packages; abstractions separated from implementation so adopters can take only what they need.
- **Non-functional priorities** (ordered): 1) package/dependency hygiene, 2) wire and storage format stability, 3) test coverage of public behavior.
- **Design rationale pointers:** `docs/` per-topic docs (Events.md, Commands.md, ValueObjects.md, ...); `NUGET_PUBLISHING.md`.
- **De-scoped areas:** no UI, no app host; infrastructure providers are optional packages.
- **Do-not-touch boundaries:** persisted event formats, `EventSource`/`Subject` value formats, public namespaces of shipped packages without an approved brief.

| ID | Rule | Priority | Enforced via |
|---|---|---|---|
| R-1 | Every shipped project is its own NuGet package (`PackageId` in csproj); abstraction packages carry no implementation dependencies | [invariant] | WR-cascade-dotnet C-3 |
| R-2 | Domain contracts are `record` types or interfaces; value objects implement `IValueObject<T>` and are immutable records | [invariant] | WR-cascade-dotnet C-2 |
| R-3 | `netstandard2.1` compatibility must be preserved in Abstract assemblies and Contract: no APIs unavailable there without a guard or polyfill | [invariant] | WR-cascade-dotnet C-1 |
| R-4 | Serialization uses `System.Text.Json` with the converters in `CascadeEsdm.Contracts.Serialisation`; type-name encoding rules are shared, not per-consumer | [invariant] | WR-cascade-dotnet T-1 |
| R-5 | Tests use xUnit + FluentAssertions; mocking via NSubstitute or Moq as neighboring tests do | [preference] | none |
| R-6 | New projects must be added to `Cascade.Esdm.slnx`, `Directory.Build.props`-driven conventions, and `build-local.ps1` pack list in dependency order | [invariant] | WR-cascade-dotnet C-3 |
| R-7 | `UseProjectReferences` toggle must keep working: csproj files reference siblings via `ProjectReference` when true and `PackageReference` with `$(CascadeVersion)` when false | [invariant] | WR-cascade-dotnet C-3 |
| R-8 | Changes to shipped public API, package/dependency graph, namespaces, or behavior described in `docs/` must update the relevant docs and `README.md` in the same change | [invariant] | WR-cascade-dotnet S-4 merge-readiness review |
| R-9 | `CascadeEsdm.Contracts` is referenced explicitly only by `CascadeEsdm.SharedKernel.Abstractions`; downstream packages consume it transitively and MUST NOT add explicit Contracts references without a documented reason | [invariant] | WR-cascade-dotnet C-3 |
| R-10 | Custom failure exception type names must communicate the function that failed rather than the host or endpoint that observed it, so telemetry and exception chains carry functional context (for example, use `ProjectionFailedException` rather than `ProjectionListenerException`) | [invariant] | WR-cascade-dotnet S-4 merge-readiness review |
| R-11 | Do not place comments into code; they become stale and provide outdated guidance | [invariant] | WR-cascade-dotnet S-3 |
| R-12 | When a file is named for the interface, class, or interface/implementation pair it contains, renaming those types must include renaming the file so the filename continues to match the primary type name; for an interface/implementation pair, the implementation class name is primary | [invariant] | WR-cascade-dotnet S-4 merge-readiness review |

## 3. Operating playbook [core]

- **Setup:** `dotnet restore` (or `./build-local.ps1` which restores, builds, tests, packs).
- **Build and run:** `dotnet build --configuration Release`; tests `dotnet test --configuration Release --no-build`. Full pipeline incl. NuGet pack verification: `./build-local.ps1`.
- **Testing expectations:** unit tests per test project under `tests/`; functional/integration tests live in `CascadeEsdm.WriteModel.Tests/FunctionalTests` or `CascadeEsdm.ReadModel.Tests/FunctionalTests`, depending on scope. New behavior needs tests; moved code keeps its tests.
- **Debugging practices:** standard `dotnet` CLI; test output via `--logger trx`.
- **CI and release flow:** PRs run `pr-validation.yml` (build + test + coverage); merges to master/develop run `ci-cd.yml`; `publish-packages.yml` publishes.
- **Conventions:** file-scoped namespaces, `Nullable`/`ImplicitUsings` enabled, primary constructors avoided in favor of explicit ones on records with `[JsonConstructor]` where needed.
- **Patterns and examples:** envelope/value-object patterns in `src/contracts/CascadeEsdm.Contracts`; docs in `/docs/`.

## 4. Context engineering rules [extend]

- **Context budget:** mission pack target ≈ one screen of rules plus pointers; load source sections on demand only.
- **Mission pack carry-over:** §5 owners, risk tiers, consult protocol, RR authorship policy, secrets handling — always excerpted into mission packs.
- **Priority semantics:** invariant over preference; narrower scope over broader scope.
- **Retrieval rules:** truth lives in source (`src/`, `tests/`, csproj files, `Directory.Build.props`, workflows); `docs/` is explanatory and may lag code — verify against code.
- **Quarantine policy:** `bin/`, `obj/`, `artifacts/`, `local-feed/` are generated; do not treat as sources. `plans/` are historical notes.
- **Compaction visibility rules:** mission ID, approved brief path, open CRPs, and must-escalate items must survive compaction.
- **Contradiction handling:** code wins over docs; on unresolved rule conflict follow the contradiction rule in §5 or raise a CRP.

## 5. Governance and safety [core]

- **Owners** (area → owner/role):
  - whole repo / packaging / releases → Tim Genge (repo owner)
  - `src/shared/` kernel and abstractions → Tim Genge
  - `src/write/`, `src/read/` → Tim Genge
  - `src/infrastructure/` providers → Tim Genge
  - `tests/` fixtures (`TestDomain`, `OtherTestDomain`) → Tim Genge
- **Approval thresholds / risk tiers:** defined in `WR-cascade-dotnet` frontmatter (`low`/`medium`/`high`).
- **Consult protocol:** any `T-n` trigger → Consultation Request Pack (`ase-consultation-request`) citing `WR-cascade-dotnet T-n`; target role repo owner; urgency per trigger table.
- **Resolution Record authorship policy:** high-risk decisions (T-1, T-2, T-5) require a named human RR; medium/low may be recorded by the agent and acknowledged at merge-readiness.
- **Secrets handling:** no secrets in repo; NuGet/API keys only via CI secrets; never commit `local-feed/` or `artifacts/`.
- **Risky operations:** force-push, history rewrite, package publish, and deleting persisted-format compatibility shims are forbidden without explicit human approval.
- **Required evidence for sensitive changes:** public API diffs, serialization round-trip tests, and pack-build output (`build-local.ps1`) for package-graph changes.

## 6. Lifecycle and references [extend]

- **Precedence:** org policy > this cross-cutting pack > narrower packs (none yet) > mission packs.
- **Deprecations:** none yet.
- **Retirement rules:** a pack retires via Resolution Record; mission packs close (`status: closed`) when their mission is done.
- **References:** `AGENTS.md`, `/docs/readme.md`→per-topic docs, `NUGET_PUBLISHING.md`, `.github/workflows/`, `build-local.ps1`.

## Changelog

| Version | Date | Change | Source (RR / review link) | Approved by |
|---|---|---|---|---|
| 1 | 2026-12-07 | Initial | MB-0001 drafting | Tim Genge |
| 2 | 2026-12-08 | Added `src/contracts/` to map; new R-9 (Contracts referenced only by SharedKernel.Abstractions, transitive flow downstream); updated stale patterns pointer | RR-0001 | Tim Genge |
| 3 | 2026-12-08 | Tech-stack line notes `CascadeEsdm.ReadModel` `net10.0`-only exception (net8.0 target dropped) | MB-0004 | Tim Genge |
| 4 | 2026-12-21 | Added R-10 requiring custom failure exception type names to identify the failed function rather than the observing host or endpoint, preserving functional context in telemetry and exception chains | [PR #44 review comment](https://github.com/tsgenge/cascade/pull/44#discussion_r5001766155) | Tim Genge |
| 5 | 2026-12-23 | Added R-11 prohibiting code comments and R-12 requiring file renames when the primary contained interface/class or interface/implementation pair is renamed | Tim Genge direct instructions during MB-0008/PR #47 review | Tim Genge |
