---
id: MRP-MB-0007
title: Build warning remediation
mission: MB-0007@1
runbook: WR-cascade-dotnet@3
mission_runbook: none
mentorship: MP-MB-0007@1
mentorship_packs:
  - MP-cascade-core@4
resolutions: []
readiness: code-complete
branch: mb-0007-build-warning-remediation
reviewed_commit: 9f12902097deb75c5a6e1ceb7bebf0efabf23495
pr: https://github.com/tsgenge/cascade/pull/46
risk_tier: medium
created: 2026-12-21
review_outcome: pending
review_resolution: none
---

# MRP-MB-0007: Build warning remediation

## Summary [core]

Code-complete: all 8 acceptance properties have passing local evidence after PR review corrections. Debug and Release builds report 0 warnings/0 errors, the full Release suite passes 690/690, and the C-4 local pipeline exits green.
No public API, package dependency, target-framework, persisted-format, or wire-format diff was introduced. Reflection-invariant failures in `ValueObjectConverter` now throw explicit `JsonException`s for invalid value-object shapes, with regression coverage.
Decision needed: repo-owner judgment of `accept`, `changes required`, or `reject` on https://github.com/tsgenge/cascade/pull/46.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| 9f12902097deb75c5a6e1ceb7bebf0efabf23495 | pending | pending | pending | none | awaiting explicit repo-owner merge-readiness judgment |

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: `dotnet build Cascade.Esdm.slnx` completes successfully with 0 warnings and 0 errors | Final Debug build | `artifacts/mb-0007-review-debug-build.log`: Build succeeded, 0 Warning(s), 0 Error(s) | pass |
| AC-2: `dotnet build Cascade.Esdm.slnx --configuration Release` completes successfully with 0 warnings and 0 errors | Final Release build | `artifacts/mb-0007-review-release-build.log`: Build succeeded, 0 Warning(s), 0 Error(s) | pass |
| AC-3: every unique warning site in the brief is accounted for as fixed or narrowly suppressed | Warning-site disposition review | All 10 sites mapped: test CS0219/CS8602 fixed in test source; `ValueObjectConverter` line 22/41/42 nullability sites fixed with explicit reflection-invariant `JsonException` guards; `PolymorphicTypeConverter` line 39 fixed with nullable-aware cast and line 83 fixed by capturing the runtime type once under the non-null converter contract; `CosmosJsonNetSerializer` line 31 fixed with a contract-preserving null-forgiving return; `CommandExecutorBuilder` lines 36/69 narrowly suppress intentional CS0618 compatibility-interface references with immediate restore | pass |
| AC-4: no serialized payload shape, type-name encoding, persisted document representation, public namespace, public API signature, target framework, or package dependency changes | Diff inspection plus serialization tests | Implementation diff touches only warning-site production files and tests; no csproj, props, namespace, signature, serializer-settings, or type-name-resolver changes; serialization round-trip tests pass in full Release suite | pass |
| AC-5: existing command executor registration and lookup behavior remains unchanged, including aggregate-level executor resolution through the intentionally obsolete compatibility abstraction | Focused command tests and full Release suite | `CommandExecutorBuilderTests.AddCommandExecutor_RegistersExecutorAndAggregateLevelCompatibilityInterface`; existing `CommandExecutorFactoryTests` pass; full WriteModel suite 291/291 | pass |
| AC-6: serialization and value-object behavior remains covered by green existing tests, plus focused regression tests where remediation touches behavior-adjacent null handling | Contracts and storage tests | Existing value-object round trips pass; new `ValueObjectConverterTests` cover non-generic value-object and missing-public-`Value` failure behavior; new `CosmosJsonNetSerializerTests` cover null deserialization preservation and string round trip; full Contracts suite 127/127 | pass |
| AC-7: no broad suppression is introduced | Diff inspection | No `<NoWarn>`, project settings, nullable settings, or broad file-level suppression added; only two tightly scoped CS0618 pragma pairs with immediate restore in `CommandExecutorBuilder` | pass |
| AC-8: `dotnet test --configuration Release --no-build` is green after the Release build | C-2 full suite | `artifacts/mb-0007-review-release-tests.log`: Contracts 127/127, EventExtractor 100/100, SharedKernel 13/13, ReadModel 159/159, WriteModel 291/291; total 690/690 passed | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build Cascade.Esdm.slnx --configuration Release --nologo -v:m` | Pass: 0 warnings, 0 errors | `artifacts/mb-0007-review-release-build.log` |
| C-2 | `dotnet test Cascade.Esdm.slnx --configuration Release --no-build --nologo -v:m` | Pass: 690/690 | `artifacts/mb-0007-review-release-tests.log` |
| C-3 | not run | Not applicable: no csproj/packaging files changed; package path was nevertheless exercised by C-4 | n/a |
| C-4 | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./build-local.ps1 -Version 1.0.0-local-mb0007-review` | Pass: restore, Release build/test suite, and pack completed successfully with exit code 0 | `artifacts/mb-0007-review-build-local.log` |
| Debug build | `dotnet build Cascade.Esdm.slnx --nologo -v:m` | Pass: 0 warnings, 0 errors | `artifacts/mb-0007-review-debug-build.log` |
| Focused contracts tests | `dotnet test tests/CascadeEsdm.Contracts.UnitTests/CascadeEsdm.Contracts.UnitTests.csproj --no-build --nologo -v:m --filter "FullyQualifiedName~ValueObjectConverterTests\|FullyQualifiedName~SerialisationTypeEncodingTests\|FullyQualifiedName~EventEnvelopeTests"` | Pass: 25/25 | `artifacts/mb-0007-review-focused-contracts-tests.log` |
| Focused write/storage tests | `dotnet test tests/CascadeEsdm.WriteModel.Tests/CascadeEsdm.WriteModel.Tests.csproj --no-build --nologo -v:m --filter "FullyQualifiedName~CommandExecutorBuilderTests\|FullyQualifiedName~CosmosJsonNetSerializerTests\|FullyQualifiedName~CommandExecutorFactoryTests"` | Pass: 13/13 | `artifacts/mb-0007-review-focused-write-tests.log` |

- **New tests added:** `ValueObjectConverterTests` invalid-shape regression coverage; `CommandExecutorBuilderTests` aggregate-level compatibility registration coverage; `CosmosJsonNetSerializerTests` null-preservation and round-trip coverage.
- **Edge and failure cases covered:** non-generic value-object failure, explicitly implemented/missing public `Value` failure, Cosmos JSON `null`, command executor aggregate-level service lookup, existing serialization round trips, existing Docker-backed integration suite.
- **Property-style checks:** serialized value-object and envelope round trips preserve values/type names; command compatibility registration resolves to the same executor instance; Cosmos serializer preserves existing `null` behavior.
- **Relevant logs:** `artifacts/mb-0007-review-debug-build.log`, `artifacts/mb-0007-review-release-build.log`, `artifacts/mb-0007-review-release-tests.log`, `artifacts/mb-0007-review-build-local.log`.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** compiler output is now zero-warning in both Debug and Release; `git diff --check` clean.
- **Complexity signals:** small localized diffs; no new control-flow except explicit invalid-state guards in `ValueObjectConverter`.
- **Change coherence** (touch set matches scope): all production and test changes are inside the MB-0007 touch set; no unrelated files changed.
- **Style adherence:** file-scoped namespaces, existing xUnit + FluentAssertions patterns, neighboring serializer exception style, and narrowly scoped pragma usage.

## 4. Rationale and trade-offs [core]

- **What was done:** removed test-only warning sources; made contracts serialization reflection/null handling explicit; preserved Cosmos null semantics while satisfying nullable analysis; acknowledged the intentional obsolete command-executor compatibility bridge with tightly scoped suppression; added focused regression coverage. PR review feedback was applied by centralizing duplicated value-type reflection in a private helper and adding `IValueObject<>` guidance to its error message; the Cosmos null question is answered by compile-time-only `!` semantics plus the `FromStream_WhenJsonNull_ReturnsNull` regression test.
- **Why this approach:** it removes the warning noise with minimal successful-path behavioral risk and avoids redesigning stable serialization or command-composition infrastructure.
- **Alternatives considered and why rejected:** removing `ICommandExecutor<TAggregate>` or changing registration semantics rejected as a forbidden public/runtime compatibility change; broad suppression or `<NoWarn>` rejected because it would hide future warnings; changing Cosmos `null` deserialization to throw rejected as an externally visible semantic change not required to remove the warning; serializer redesign rejected as out of scope.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| Baseline warning inventory captured and grouped | yes | none | 16 warning instances/10 unique sites recorded in the brief |
| Test-only warnings resolved without weakening assertions | yes | none | unused local removed; assembly-qualified-name nullability made explicit while preserving the assertion |
| Contracts serialization warnings resolved with serialization tests green and no payload-shape changes | yes | none | full Contracts suite 127/127; round trips green |
| Cosmos serializer warning resolved with storage serialization behavior explicitly evidenced | yes | none | null preservation and round-trip regression tests added |
| Command composition warnings resolved with executor registration/factory behavior unchanged | yes | none | narrow intentional-use suppression plus direct registration regression coverage |
| Debug and Release builds both report 0 warnings/0 errors; full tests green | yes | none | final builds and 690/690 Release suite green; C-4 green |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Baseline Release tests before starting Rancher Desktop | failed for environmental Docker unavailability, unrelated to code | 20 WriteModel fixture failures plus ReadModel container fixture failure | `artifacts/mb-0007-baseline-release-tests.log` |
| Start Rancher Desktop and rerun Docker-backed suite | passed | Docker server reachable; full Release suite 690/690 | `artifacts/mb-0007-review-release-tests.log` |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: log
    pointer: artifacts/mb-0007-review-debug-build.log
    access: internal
  - id: E-2
    type: log
    pointer: artifacts/mb-0007-review-release-build.log
    access: internal
  - id: E-3
    type: test-run
    pointer: artifacts/mb-0007-review-release-tests.log
    access: internal
  - id: E-4
    type: test-run
    pointer: artifacts/mb-0007-review-build-local.log
    access: internal
  - id: E-5
    type: test-run
    pointer: artifacts/mb-0007-review-focused-contracts-tests.log
    access: internal
  - id: E-6
    type: test-run
    pointer: artifacts/mb-0007-review-focused-write-tests.log
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0007@1
- **Workflow Runbook:** WR-cascade-dotnet@3
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0007@1, derived from MP-cascade-core@4
- **Resolution Records:** none
- **Consultation Request Packs raised:** none
- **Key tool outputs / logs / traces:** final Debug/Release build logs, full Release test log, focused test logs, C-4 build-local log under ignored `artifacts/`

## 9. Risk and rollout plan [core]

- **Blast radius:** narrow code footprint in central serialization, Cosmos serialization, and command composition; behavioral coupling is high by design, so evidence includes full solution tests and Docker-backed integration tests.
- **Backward compatibility:** no public API, dependency, target-framework, namespace, persisted-format, wire-format, or successful-path behavior changes. Invalid value-object shapes now fail with explicit `JsonException` rather than incidental null failures.
- **Rollout steps:** review diff and MRP, then merge through normal repo process; no migration or consumer action required.
- **Rollback plan:** revert implementation commit `9f12902097deb75c5a6e1ceb7bebf0efabf23495` if regression is discovered.
- **Open risks:** no unresolved technical risks. Repo-owner review is pending on PR #46.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets added; test output may contain existing emulator-only connection strings.
- **Data-handling constraints:** no production data or persisted migration involved.
- **Retention expectations:** ASE artifacts remain in repo; command-output logs are local ignored evidence and can be regenerated from the commands above.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new.
- **Compatibility notes:** preserve existing `ICommandExecutor<TAggregate>` compatibility bridge and Cosmos null deserialization semantics.
- **Recommended sequencing:** safe to review/merge after repo-owner MRP judgment; no coordination with other missions required.
- **Flags:** none.
