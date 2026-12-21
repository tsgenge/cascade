---
id: MB-0007
title: Build warning remediation
version: 1
status: active
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-21
risk_tier: medium
mentorship: ase/missions/MB-0007/mentorship/MP-MB-0007.md
mentorship_packs:
  - MP-cascade-core@4
runbook: WR-cascade-dotnet@3
mission_runbook: none
continuity_pack: ase/missions/MB-0007/continuity/CP-MB-0007.md
resolutions: []
created: 2026-12-21
---

# MB-0007: Build warning remediation

## 1. Goal and intent [core]

- **Objective:** Remove all compiler warnings from the solution build output while preserving public APIs, package boundaries, persisted formats, wire formats, and successful-path runtime behavior. Resolve root causes where they are clear; use only narrow, justified suppression where the warning identifies intentional design rather than a defect.
- **User value:** a warning-free build keeps the output trustworthy, makes new warnings immediately visible, and reduces the chance that serialization nullability or compatibility warnings hide real defects.
- **Non-goals:**
  - No redesign of command executor registration, serialization converters, Cosmos storage, or public package APIs.
  - No removal of the intentionally obsolete `ICommandExecutor<TAggregate>` compatibility abstraction.
  - No persisted-format, wire-format, namespace, package-dependency, target-framework, or public API changes.
  - No repository-wide warning suppression, `<NoWarn>` additions, nullable-disable changes, or `TreatWarningsAsErrors` CI/policy changes.
  - No package publish, version bump, release work, or broad cleanup unrelated to current warnings.
- **Non-negotiable constraints:**
  - `netstandard2.1` compatibility is preserved where currently required.
  - Serialization output shape, type-name encoding, and persisted document representations must not change.
  - Existing successful-path behavior must remain unchanged; if the correct remediation requires changing error-path semantics or intentional compatibility behavior, stop and escalate rather than silently changing it.
  - Any suppression must be narrow, warning-specific, and limited to the smallest justified span. Project-level suppression and broad file-level suppression are forbidden.
  - Warning fixes must not weaken tests or delete meaningful assertions merely to make warnings disappear.

## 2. Conceptual plan [core]

- **Strategy:** Treat the current build as a finite warning inventory rather than a general cleanup mission. Group warnings by site and correct them in increasing order of coupling: test-only warnings first, then reflection/nullability warnings in contracts serialization, then the Cosmos serializer null-return warning, and finally the intentional obsolete-interface references in command composition. Before changing production serialization or composition code, use existing tests and focused inspection to establish whether the warning can be removed by annotation-only/nullability-aware changes or requires a semantic decision. Prefer explicit reflection-invariant validation in serialization internals where a value is structurally required; do not alter payload shape or successful conversions.
- **Warning triage baseline:** both the default Debug build and the Release build on 2026-12-21 succeeded with 16 warning instances across 10 unique warning sites. Multi-targeting repeats most production warnings across `netstandard2.1` and `net10.0`. Ratings use **resolution risk** = likelihood that the fix introduces a behavioral, API, serialization, or compatibility regression; **blast radius** = breadth of code/behavior affected if the fix expands beyond the immediate site.

  | Warning group | Sites / instances | Resolution risk | Blast radius | Assessment and preferred direction |
  |---|---:|---|---|---|
  | `tests/CascadeEsdm.Contracts.UnitTests/ValueObjects/SubjectTests.cs(69)` CS0219 unused `aggregate` variable | 1 / 1 | Low | Low | Test-local cleanup; either use the variable in the assertion or remove it without weakening the test. |
  | `tests/CascadeEsdm.Contracts.UnitTests/Serialisation/SerialisationTypeEncodingTests.cs(32)` CS8602 possible null dereference of `AssemblyQualifiedName` | 1 / 1 | Low | Low | Test-local nullability correction; preserve the exact schema-name assertion. |
  | `src/contracts/CascadeEsdm.Contracts/Serialisation/ValueObjectConverter.cs` CS8604/CS8602 at lines 22, 41, 42 | 3 / 5 | Medium | High behavioral coupling, narrow code footprint | Reflection over `IValueObject<T>` and `Value` is central to value-object serialization. The likely fix is localized null-aware validation of reflection results, but incorrect handling can affect all value-object serialization. |
  | `src/contracts/CascadeEsdm.Contracts/Serialisation/PolymorphicTypeConverter.cs` CS8600/CS8602 at lines 39, 83 | 2 / 4 | Medium | High behavioral coupling, narrow code footprint | Polymorphic serialization is core contract infrastructure. The likely fix is nullability-correct casting/dereferencing that preserves output shape, but invalid assumptions can affect event and command serialization broadly. |
  | `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosJsonNetSerializer.cs(31)` CS8603 possible null return | 1 / 1 | Medium | High behavioral coupling, narrow code footprint | Cosmos document deserialization is storage-critical. The correct null contract must be established before changing behavior; a null-forgiving fix is acceptable only if it accurately represents the existing serializer contract. |
  | `src/write/CascadeEsdm.WriteModel/Composition/CommandExecutorBuilder.cs` CS0618 references to obsolete `ICommandExecutor<TAggregate>` at lines 36, 69 | 2 / 4 | High | High | The obsolete base interface appears intentional: it is still the aggregate-level service key consumed by `CommandExecutorFactory<TAggregate>`. Removing or replacing those registrations can alter public/runtime composition behavior. Narrow suppression may be the correct resolution if the compatibility bridge is deliberate. |

- **Checkpoints:**
  1. Baseline warning inventory captured and grouped; no unresolved questions about which sites are in scope.
  2. Test-only warnings resolved without weakening assertions.
  3. Contracts serialization warnings resolved with serialization tests green and no payload-shape changes.
  4. Cosmos serializer warning resolved with storage serialization behavior explicitly evidenced.
  5. Command composition warnings resolved with executor registration/factory behavior unchanged.
  6. Debug and Release builds both report 0 warnings and 0 errors; full tests green.
- **Slow-mode triggers / decision boundaries:**
  - Stop if removing a warning requires changing serialized output, type names, persisted document shape, public signatures, target frameworks, or package dependencies.
  - Stop if `CosmosJsonNetSerializer.FromStream<T>` null semantics cannot be resolved without choosing externally visible error behavior not already covered by tests or docs.
  - Stop if the obsolete executor-interface warnings appear to require removing or redesigning the aggregate-level registration bridge rather than narrowly acknowledging intentional use.
  - Stop if additional warnings appear after remediation and cannot be classified within the approved touch set.

## 3. Success criteria [core]

- **In scope:** the ten unique warning sites listed in §2; focused production changes in `src/contracts/CascadeEsdm.Contracts/Serialisation/`, `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosJsonNetSerializer.cs`, and `src/write/CascadeEsdm.WriteModel/Composition/CommandExecutorBuilder.cs`; focused test changes in `tests/CascadeEsdm.Contracts.UnitTests/`; additional focused regression tests in existing test projects where needed to prove behavior preservation.
- **Out of scope:** unrelated warnings in generated artifacts or historical ASE documents; general nullable-enablement cleanup; command executor API redesign; serializer redesign; new warning policy enforcement; package/version/release changes; new dependencies; new projects.
- **Acceptance properties:**
  - AC-1: `dotnet build Cascade.Esdm.slnx` completes successfully with 0 warnings and 0 errors.
  - AC-2: `dotnet build Cascade.Esdm.slnx --configuration Release` completes successfully with 0 warnings and 0 errors.
  - AC-3: Every unique warning site in §2 is accounted for in the delivery evidence as either fixed at the source or narrowly suppressed because the warned-about usage is intentional.
  - AC-4: No serialized payload shape, type-name encoding, persisted document representation, public namespace, public API signature, target framework, or package dependency changes.
  - AC-5: Existing command executor registration and lookup behavior remains unchanged, including aggregate-level executor resolution through the intentionally obsolete compatibility abstraction.
  - AC-6: Serialization and value-object behavior remains covered by green existing tests, plus focused regression tests where the remediation touches behavior-adjacent null handling.
  - AC-7: No broad suppression is introduced: no `<NoWarn>` additions, no project-level suppression, no repository- or file-wide `#pragma warning disable` without immediate restore, and no nullable feature disablement.
  - AC-8: `dotnet test --configuration Release --no-build` is green after the Release build.
- **Preconditions:** feature branch from `develop`; baseline Debug/Release warning inventory captured; clean working tree before implementation begins.
- **Postconditions:** solution build output is warning-free in Debug and Release; every warning-site disposition is traceable; behavior and compatibility are preserved.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Touch set:**
  - Files / modules: `src/contracts/CascadeEsdm.Contracts/Serialisation/{PolymorphicTypeConverter.cs,ValueObjectConverter.cs}`, `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosJsonNetSerializer.cs`, `src/write/CascadeEsdm.WriteModel/Composition/CommandExecutorBuilder.cs`, `src/write/CascadeEsdm.WriteModel.Abstractions/CommandHandling/ICommandExecutor.cs` (inspection/reference only), `src/write/CascadeEsdm.WriteModel/CommandHandling/CommandExecutorFactory.cs` (inspection/reference only), `tests/CascadeEsdm.Contracts.UnitTests/**`, `tests/CascadeEsdm.WriteModel.Tests/**`, `tests/CascadeEsdm.Infrastructure.Tests/**` where focused regression evidence is needed
  - Domains: contracts-serialization, cosmos-storage, write-model-composition, test-hygiene
  - Change classes: warning-remediation, nullability-annotation, targeted-suppression, test-coverage
- **Key files / modules:**
  - `src/contracts/CascadeEsdm.Contracts/Serialisation/PolymorphicTypeConverter.cs`
  - `src/contracts/CascadeEsdm.Contracts/Serialisation/ValueObjectConverter.cs`
  - `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosJsonNetSerializer.cs`
  - `src/write/CascadeEsdm.WriteModel/Composition/CommandExecutorBuilder.cs`
  - `src/write/CascadeEsdm.WriteModel.Abstractions/CommandHandling/ICommandExecutor.cs`
  - `src/write/CascadeEsdm.WriteModel/CommandHandling/CommandExecutorFactory.cs`
  - `tests/CascadeEsdm.Contracts.UnitTests/Serialisation/SerialisationTypeEncodingTests.cs`
  - `tests/CascadeEsdm.Contracts.UnitTests/ValueObjects/SubjectTests.cs`
- **Architectural boundaries:** contracts serialization remains in `CascadeEsdm.Contracts`; Cosmos serialization remains infrastructure-specific; write-model composition remains in `CascadeEsdm.WriteModel`; no infrastructure dependency on write/read model assemblies and no new dependency edges.
- **Known gotchas:**
  - Most production warnings are duplicated because `Directory.Build.props` multi-targets `netstandard2.1;net10.0`; warning instance counts are not unique defect counts.
  - `System.Text.Json` nullability annotations differ enough across target/framework combinations that `ValueObjectConverter.cs(41)` appears only for `net10.0` while the same site should still be corrected consistently.
  - `ICommandExecutor<TAggregate>` is marked obsolete to prevent direct implementation, but `CommandExecutorFactory<TAggregate>` still consumes it as the aggregate-level service key; neighboring code already uses tightly scoped CS0618 suppression for this intentional relationship.
  - `JsonSerializer.Deserialize` can statically produce null even when the generic type argument is non-nullable; deciding whether null is impossible, invalid, or valid is a semantic decision, not merely an annotation decision.
  - `CosmosJsonNetSerializer.FromStream<T>` has a stream-pass-through path and a deserialize path; remediation must not confuse those cases.
- **Mentorship Packs in scope:** `ase/missions/MB-0007/mentorship/MP-MB-0007.md` (sources: MP-cascade-core@4)
- **Mentorship rules relied on:** MP-cascade-core@4#R-1, R-2, R-3, R-4, R-5, R-7, R-8, R-9, R-10.
- **Workflow Runbook entry point:** WR-cascade-dotnet@3; mission runbook `none`.
- **Examples to follow:** tightly scoped obsolete-use suppression in `src/write/CascadeEsdm.WriteModel.Abstractions/CommandHandling/ICommandExecutor.cs` and `src/write/CascadeEsdm.WriteModel/CommandHandling/CommandExecutorFactory.cs`; existing serialization tests under `tests/CascadeEsdm.Contracts.UnitTests/Serialisation/`; command composition tests under `tests/CascadeEsdm.WriteModel.Tests/UnitTests/`.
- **Data model notes:** event/command polymorphism and value objects are serialized with `System.Text.Json` converters in `CascadeEsdm.Contracts.Serialisation`; `$type` type-name encoding is shared contract behavior and must not change.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** minimal diffs; nullability-correct locals and guard clauses; explicit `JsonException` for impossible reflection-invariant violations where that matches neighboring serializer behavior; focused regression tests around changed null handling; narrow `#pragma warning disable`/`restore` only when the warned usage is deliberate and no behavior change is intended.
- **Areas to avoid:** broad file-level suppression, project-level `<NoWarn>`, changing `Nullable` or target-framework settings, weakening test assertions, renaming public types/members, changing serialization settings/converters, and restructuring executor registration.
- **Do-not-touch APIs:** `ICommandExecutor<TCommand, TAggregate>`, `ICommandExecutor<TAggregate>`, `JsonConverter<IValueObject>` public surface, `CosmosJsonNetSerializer` public constructors and inheritance surface, serialization type-name encoding, and all package/dependency graph files unless a warning cannot otherwise be fixed and the owner approves through escalation.
- **Compatibility constraints:** consumers must observe the same successful serialization, deserialization, Cosmos read/write, command registration, and command execution behavior. Error-path changes require explicit evidence that the previous behavior was invalid and not part of the public contract; otherwise escalate.
- **Security constraints:** no secrets in source or tests; do not alter security-context serialization or claims/tenant handling.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Run `dotnet build Cascade.Esdm.slnx` after remediation | Command output showing `0 Warning(s)` and `0 Error(s)` |
| AC-2 | Run `dotnet build Cascade.Esdm.slnx --configuration Release` after remediation | Command output showing `0 Warning(s)` and `0 Error(s)` |
| AC-3 | Map each of the ten baseline warning sites to its final diff disposition | Warning-site disposition table in Continuity Pack or Merge-Readiness Pack |
| AC-4 | Inspect diff and run relevant serialization tests | Diff summary plus test names/results proving no format/API/dependency changes |
| AC-5 | Run command executor factory/composition tests | Test names/results demonstrating registration and lookup behavior |
| AC-6 | Run contracts serialization/value-object tests and any new focused regression tests | Test names/results |
| AC-7 | Inspect diff for suppression and build-settings changes | Diff summary showing no forbidden suppression or settings changes |
| AC-8 | Run `dotnet test --configuration Release --no-build` | Full test summary |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 and C-2 at S-3; C-3 only if csproj/packaging files change (not expected); C-4 at S-4 because the brief is medium risk.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact local nullability annotations, null checks, guard clauses, and regression-test shapes inside the approved touch set.
  - Whether test-only warnings are fixed by using or removing the offending variable/expression, provided assertions are not weakened.
  - Whether the intentional `ICommandExecutor<TAggregate>` references use tightly scoped suppression or another exactly equivalent behavior-preserving representation.
  - Sequencing of warning groups and whether focused regression tests are added to existing test projects.
- **Must escalate** (decision → target role):
  - Persisted or wire format change, including serialization output shape or `$type` type-name encoding → Tim Genge (T-1)
  - Public package API, namespace, obsolete-interface removal, or externally visible command-composition behavior change → Tim Genge (T-2)
  - New external NuGet dependency → Tim Genge (T-3)
  - Scope, touch-set, acceptance-property, or conceptual-plan change, including discovery of additional production warning groups → Tim Genge (T-4)
  - Security-relevant change → Tim Genge (T-5)
  - Error-path semantic change not clearly validated as internal/invalid-state correction → Tim Genge
  - Project-level suppression, `<NoWarn>`, nullable-disablement, or broad suppression as a proposed resolution → Tim Genge
- **Forbidden actions:** publishing packages, version bumps, force-push/history rewrite, committing secrets, changing target frameworks, disabling nullable analysis, adding `<NoWarn>`, broad warning suppression, deleting or repurposing the obsolete executor compatibility abstraction, changing serialized output or persisted representations, deleting meaningful tests/assertions.
- **Stop conditions:** any T-n trigger; the only available fix would change public/runtime behavior outside the approved envelope; additional warning categories appear outside the approved touch set; tests cannot be made green after reasonable effort.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 plus the mission-specific error-path and broad-suppression escalations listed above.
- **Acceptable risk thresholds:** brief risk tier `medium`; reversible local implementation decisions may be made and recorded in the Continuity Pack, while externally visible semantics require explicit owner approval.

## 8. Version management [core]

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-21 | Initial | — |
| 1 | 2026-12-21 | Status `draft` → `approved` on explicit approval "Approve MB-0007 and execute it now" | — |
| 1 | 2026-12-21 | Status `approved` → `active`; execution started under the same instruction | — |
