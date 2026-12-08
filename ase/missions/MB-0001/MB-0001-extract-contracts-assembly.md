---
id: MB-0001
title: Extract event/command contracts to CascadeEsdm.Contracts
version: 3
status: active
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-07
risk_tier: high          # high: public package API + namespace changes, persisted-format audit required
mentorship: ase/missions/MB-0001/mentorship/MP-MB-0001.md
mentorship_packs:
  - MP-cascade-core@2
runbook: WR-cascade-dotnet@2
mission_runbook: none
continuity_pack: ase/missions/MB-0001/continuity/CP-MB-0001.md
resolutions:
  - RR-0001
created: 2026-12-07
---

# MB-0001: Extract event/command contracts to CascadeEsdm.Contracts

## 1. Goal and intent [core]

- **Objective:** Extract `EventEnvelope`, `CommandEnvelope`, `ICommandEnvelope`, `ICommand`, `IDomainEvent`, their related value objects (`Subject`, `EventSource`, `ClientChannel`, `Tenant`, `IValueObject`), security context types (`AuthenticatedContext`, `UserIdentity`, `Claim`), the `System.Text.Json` serialisation components, and the `ToGuid` string extension into a new top-level, dependency-free assembly `CascadeEsdm.Contracts` (namespace root `CascadeEsdm.Contracts.*`). Adopters should be able to implement event/command transmission against Contracts without referencing ESDM machinery (SharedKernel, WriteModel, ReadModel).
- **User value:** a minimal, stable contract package for message/event transmission; ESDM-specific machinery becomes an optional layer on top.
- **Non-goals:**
  - No behavior changes to envelope construction, validation rules, or serialization output formats.
  - No moving of storage, messaging, logging, composition, or policy infrastructure.
  - No NuGet publish, release, or version bump. Updating `publish-packages.yml` so Contracts is included in future publishes IS in scope; triggering a publish is not.
  - No changes to `IAggregateRoot`, aggregates, write-model command handling internals, or read-model projections beyond namespace/reference fixes.
  - `ISecurityDescriptor` and view/security-descriptor machinery stay in SharedKernel.Abstractions.
- **Non-negotiable constraints:**
  - `CascadeEsdm.Contracts` must have zero project references (BCL + `System.Text.Json` only), preserving the `netstandard2.1;net10.0` targets.
  - `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern (MP-cascade-core@2#R-7) must hold for every touched csproj.
  - Serialized/persisted formats must not silently change; any discovered breakage escalates via WR-cascade-dotnet T-1.
  - `CascadeEsdm.Contracts` is declared explicitly only by `CascadeEsdm.SharedKernel.Abstractions`; downstream packages consume it transitively and MUST NOT add explicit Contracts references without cause (RR-0001).

## 2. Conceptual plan [core]

- **Strategy:** Create the Contracts project first as an empty shell, then move types bottom-up (value objects → security → events → commands → serialisation), updating namespaces to `CascadeEsdm.Contracts.*` as files move. Decouple aggregate-specific helpers into extension methods so Contracts stays free of `IAggregateRoot`. Then re-point all project references, update the solution/pack list, move and extend tests, and finish with a full `build-local.ps1` verification.
- **Checkpoints:**
  1. Dependency closure fully mapped: every type the moved set touches is either moved or decoupled (audit `Subject`, `EventEnvelope`, `CommandEnvelope`, `ICommand`, serialisation converters, and all `using` sites).
  2. `CascadeEsdm.Contracts` compiles standalone for both TFMs with no project references.
  3. All projects and tests compile against new namespaces; `dotnet test` green.
  4. Serialization round-trip and type-name resolution verified for moved types (see AC-5).
  5. `build-local.ps1` pack order updated and full pipeline green.
- **Slow-mode triggers / decision boundaries:**
  - Any persisted/wire format breakage discovered → stop, CRP (T-1).
  - A moved type turns out to depend on something that cannot move (e.g. `RoleBasedSecurityDescriptor`, storage interfaces) → stop, CRP (T-4).
  - Namespace scheme for sub-areas (`Commands` vs `CommandHandling`, `Serialisation` vs `Serialization`) → agent decides, records in Continuity Pack.

## 3. Success criteria [core]

- **In scope:** new Contracts project + test project; moved types; reference/namespace updates repo-wide; `build-local.ps1`, `.github/workflows/publish-packages.yml`, `.github/workflows/QUICK_START.md`, `Cascade.Esdm.slnx`, csproj graph; moved + new tests; documentation — new Contracts doc linked from `README.md` plus updates to existing `docs/` pages referencing moved types/namespaces.
- **Out of scope:** behavior changes, new features, publish/versioning, infrastructure providers, aggregate/write/read model internals.
- **Acceptance properties:**
  - AC-1: `src/contracts/CascadeEsdm.Contracts` (exact folder name agent's choice within `src/`) builds for `netstandard2.1` and `net10.0` with zero `ProjectReference`s and no implementation dependencies.
  - AC-2: Contracts contains `EventEnvelope`, `CommandEnvelope<T>`, `CommandEnvelope`, `ICommandEnvelope`, `ICommandEnvelope<T>`, `ICommand`, `IDomainEvent`, `IValueObject`/`IValueObject<T>`, `Subject`, `EventSource`, `ClientChannel`, `Tenant`, `AuthenticatedContext`, `UserIdentity`, `Claim`, `ToGuid`, and the JSON serialisation components (`PolymorphicTypeConverter`, `SchemaTypeNameMapper`, `SerialisationTypeNameResolver`, `ValueObjectConverter`, `DefaultSerialisationSettings`) — under `CascadeEsdm.Contracts.*` namespaces.
  - AC-3: `CommandEnvelope.CreateEvent` and `Subject.ForAggregate`/`EventSource.ForAggregate` aggregate-coupled helpers are exposed as extension methods outside Contracts (in WriteModel.Abstractions or SharedKernel) so Contracts has no dependency on `IAggregateRoot`; non-aggregate overloads may live in Contracts.
  - AC-4: `CascadeEsdm.SharedKernel.Abstractions`, `CascadeEsdm.WriteModel.Abstractions`, `CascadeEsdm.SharedKernel`, and all downstream projects/tests compile; `dotnet test` fully green.
  - AC-5: Serialization round-trip tests prove `EventEnvelope`, `CommandEnvelope<T>`, and moved value objects serialize/deserialize identically through the moved converters; type-name resolution (`SchemaTypeNameMapper`, `SerialisationTypeNameResolver`) behavior is covered by moved tests.
  - AC-6: New `tests/CascadeEsdm.Contracts.UnitTests` project exists in the slnx, contains the moved tests (Subject, EventSource, ClientChannel, Tenant, Claim, UserIdentity, CommandEnvelope, serialisation mapper/resolver tests) plus new `EventEnvelopeTests` covering constructors, `CreateEvent` extension flows, and JSON round-trip.
  - AC-7: `CascadeEsdm.Contracts` is included in every pack/publish pipeline in dependency-first position: `build-local.ps1` pack list, `.github/workflows/publish-packages.yml` project list, and pack examples in `.github/workflows/QUICK_START.md`; `./build-local.ps1` completes green including the `UseProjectReferences=false` pack path.
  - AC-8: Documentation is updated and extended:
    - a new `docs/Contracts.md` (name agent's choice) documents the Contracts assembly — purpose, package contents, namespace layout, and the "reference Contracts alone for transmission standards" adopter story;
    - `README.md` links to it (package table under "What's in the Box" and/or "Further Reading") and its package descriptions reflect the new dependency graph;
    - existing `docs/` pages that reference moved types or namespaces (`Commands.md`, `Events.md`, `ValueObjects.md`, and any others found by search) are updated so no doc points at removed namespaces or stale package responsibilities.
- **Preconditions:** clean baseline build/test green on the chosen branch.
- **Postconditions:** Contracts is referenceable standalone; ESDM packages depend on it transitively; no orphaned duplicate type definitions remain (verify via grep for moved type names).
- **Budgets:** none specified.

## 4. Curated context [core]

- **Key files / modules:**
  - Move sources: `src/shared/CascadeEsdm.SharedKernel.Abstractions/{Events,ValueObjects,Security,Extensions,Aggregates}`; `src/write/CascadeEsdm.WriteModel.Abstractions/{CommandEnvelope.cs,ICommandEnvelope.cs,ICommand.cs}`; `src/shared/CascadeEsdm.SharedKernel/Infrastructure/Serialisation/*`
  - Stay-behind examples: `ISecurityDescriptor`, `IAggregateRoot` (until extension-method split decided), `Infrastructure/*` (messaging, storage, logging), `Querying/*`, `Exceptions/*`
  - Tests to move: `tests/CascadeEsdm.SharedKernel.UnitTests/{ValueObjectTests,Security,Serialisation}`; `tests/CascadeEsdm.WriteModel.Tests/UnitTests/CommandHandling/CommandEnvelopeTests.cs`
  - Graph files: `Cascade.Esdm.slnx`, `Directory.Build.props`, `build-local.ps1`, `.github/workflows/publish-packages.yml`, `.github/workflows/QUICK_START.md`, all touched `.csproj`
- **Architectural boundaries:** Contracts sits below everything — SharedKernel.Abstractions, WriteModel.Abstractions, SharedKernel, and transitively all other packages reference it. Contracts references nothing in-repo.
- **Known gotchas:**
  - `Subject` uses `ValidationPatterns.GuidPattern` and `ToGuid()`; human direction: hardcode the GUID pattern as a private const in `Subject` (ValidationPatterns stays behind — its only consumer is Subject).
  - `CommandEnvelope.CreateEvent` mutates `IAggregateRoot.LastSequence`; `ICommand.GetSubject(ICommandEnvelope)` couples command contract to envelope — both move together.
  - Serialisation converters are `internal` in SharedKernel; moving them to Contracts changes accessibility — check `InternalsVisibleTo` needs (`DynamicProxyGenAssembly2`, test assemblies).
  - `EventSource.Value` embeds `AssemblyName/TypeName`; namespace moves change emitted strings — audit impact on stored events (T-1).
  - `SerialisationTypeNameResolver`/`SchemaTypeNameMapper` resolve namespace-qualified type names — namespace renames affect lookup of previously serialized payloads.
  - `build-local.ps1` and `publish-packages.yml` have hardcoded dependency-ordered project lists that must include Contracts first; `QUICK_START.md` has pack examples to update.
- **Mentorship Packs in scope:** `ase/missions/MB-0001/mentorship/MP-MB-0001.md` (sources: MP-cascade-core@2)
- **Domains / change classes:** packaging, serialization, envelopes; assembly-extraction, namespace-rename, public-api-change
- **Mentorship rules relied on:** MP-cascade-core@2#R-1, R-2, R-3, R-4, R-6, R-7, R-8, R-9 (invariants); R-5 (preference, for new tests)
- **Workflow Runbook entry point:** WR-cascade-dotnet@2
- **Examples to follow:** existing csproj dual-reference pattern (e.g. `CascadeEsdm.WriteModel.Abstractions.csproj`); existing test project layout under `tests/`.
- **Data model notes:** `EventEnvelope`/`CommandEnvelope` are `record`s with `[JsonConstructor]`s; `Subject`/`EventSource`/`ClientChannel` are `IValueObject<string>` records parsed from formatted strings — their `Value` formats are persisted/wire formats and must not change.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** mirror folder structure inside Contracts (`Events/`, `Commands/` or `CommandHandling/`, `ValueObjects/`, `Security/`, `Serialisation/`, `Extensions/`); keep `[JsonConstructor]` attributes and record shapes identical; move files with `git mv` where practical.
- **Areas to avoid:** do not change public member signatures, constructor parameter order, or JSON shapes; do not "improve" validation while moving; do not add Contracts references to projects that don't need them.
- **Do-not-touch APIs:** `IAggregateRoot`, `ISecurityDescriptor`, storage/querying/messaging interfaces, composition builders.
- **Compatibility constraints:** old namespaces (`CascadeEsdm.SharedKernel.*`, `CascadeEsdm.WriteModel`) disappear for moved types — this is an approved breaking change; do not add forwarding shims unless a T-1/T-2 consult approves them.
- **Security constraints:** `UserIdentity`/`Claim`/`AuthenticatedContext` move verbatim; no auth logic changes.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | `dotnet build` Contracts for both TFMs; inspect csproj | Build output; csproj showing no ProjectReference |
| AC-2 | File/type inventory vs list; namespace grep | List of moved files; `rg "namespace CascadeEsdm.Contracts"` output |
| AC-3 | Inspect CommandEnvelope/Subject/EventSource public surface; Contracts csproj refs | Extension method locations; proof Contracts doesn't reference IAggregateRoot |
| AC-4 | `dotnet build` + `dotnet test` solution-wide (WR-cascade-dotnet C-1, C-2) | Green test summary |
| AC-5 | Moved serialisation tests + new round-trip tests | Test names/results; any format-diff findings |
| AC-6 | New test project exists, contains moved + new tests, all pass | Test project file; test list; green run |
| AC-7 | Inspect `build-local.ps1`, `publish-packages.yml`, `QUICK_START.md` for Contracts entries in correct order; `./build-local.ps1` full run | Diff of pipeline files; script output showing Contracts packed first and all packages built |
| AC-8 | Docs diff review: new Contracts doc exists and is linked from README.md; grep for stale namespace/package references in `docs/` and `README.md` | New doc file; README.md diff; grep showing no stale references |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 (build), C-2 (tests) at S-3; C-3 (pack sanity) and C-4 (full pipeline) at S-4 given the package-graph change.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact folder location of Contracts under `src/` and of the test project under `tests/`.
  - Sub-namespace names inside `CascadeEsdm.Contracts.*`.
  - Whether non-aggregate `ForAggregate`/`CreateEvent` overloads live in Contracts or as extensions.
  - Internal file organization and `internal`→`public` adjustments needed for the move (recorded in Continuity Pack).
  - Test helper placement (e.g. shared `TestTools` duplication vs. move).
- **Must escalate** (decision → target role):
  - Persisted/wire format breakage or required compatibility shim → Tim Genge (T-1)
  - Additional public API changes beyond the approved move list → Tim Genge (T-2)
  - New external NuGet dependency → Tim Genge (T-3)
  - Scope/touch-set/AC changes → Tim Genge (T-4)
  - Security-relevant change in moved auth types → Tim Genge (T-5)
- **Forbidden actions:** publishing packages, bumping versions, force-push/history rewrite, adding project references INTO Contracts, changing serialization output formats, deleting `ValidationPatterns` or other stay-behind types without approval.
- **Stop conditions:** any T-n trigger; Contracts cannot be made dependency-free without redesign; test suite cannot be made green after reasonable effort.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 as listed above.
- **Acceptable risk thresholds:** brief risk tier `high` — all high-tier triggers are blocking; medium-tier decisions may be made and recorded if reversible.

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-07 | Initial | — |
| 2 | 2026-12-08 | Added dependency-declaration constraint (Contracts explicit only at SharedKernel.Abstractions; transitive flow accepted downstream) | RR-0001 (via CRP-0001) |
| 3 | 2026-12-08 | Governance refresh: MP-cascade-core@2 / WR-cascade-dotnet@2 refs; R-9 added to relied-on rules (RR-0001 roll-back applied) | RR-0001 |
