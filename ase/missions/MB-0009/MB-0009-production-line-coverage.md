---
id: MB-0009
title: Production assembly line coverage to 95%
version: 2
status: done
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-23
risk_tier: medium
mentorship: ase/missions/MB-0009/mentorship/MP-MB-0009.md
mentorship_packs:
  - MP-cascade-core@5
runbook: WR-cascade-dotnet@4
mission_runbook: none
continuity_pack: ase/missions/MB-0009/continuity/CP-MB-0009.md
resolutions:
  - RR-MB-0009-01
  - RR-MB-0009-02
challenge_status: changes-required-addressed-accepted
challenge_record: RR-MB-0009-01
created: 2026-12-23
---

# MB-0009: Production assembly line coverage to 95%

## 1. Goal and intent [core]

- **Objective:** Raise line coverage to at least 95% in every in-scope production assembly, measure that coverage deterministically with test code excluded, and enforce the per-assembly target in PR validation without changing production behavior.
- **User value:** adopters and maintainers gain a trustworthy regression safety net across the shipped framework components, while the coverage number becomes difficult to game because test projects, fixture domains, and tooling do not inflate it and every measured component must independently meet the target.
- **Non-goals:**
  - No coverage target for `CascadeEsdm.EventExtractor`, `CascadeEsdm.AIContext`, or `CascadeEsdm.Testing` in this mission.
  - No counting of test projects, test fixture domains, generated build output, or test-only helpers as production coverage.
  - No branch-coverage target; branch coverage may be reported diagnostically but line coverage is authoritative.
  - No production feature work, behavioral change, public API change, namespace change, persisted-format change, wire-format change, security behavior change, package publish, version bump, or release work.
  - No use of production-code coverage exclusion attributes, exclusion filters, weakened assertions, deleted meaningful tests, or assertionless invocation tests merely to reach the number.
  - No redesign of infrastructure providers or replacement of existing Testcontainers-based integration coverage.
- **Non-negotiable constraints:**
  - The in-scope production assemblies are exactly: `CascadeEsdm.Contracts`, `CascadeEsdm.SharedKernel.Abstractions`, `CascadeEsdm.SharedKernel`, `CascadeEsdm.WriteModel.Abstractions`, `CascadeEsdm.WriteModel`, `CascadeEsdm.ReadModel.Abstractions`, `CascadeEsdm.ReadModel`, `CascadeEsdm.DistributedLocks`, `CascadeEsdm.Logging.ApplicationInsights`, `CascadeEsdm.Logging.OpenTelemetry`, `CascadeEsdm.Messaging.AzureServiceBus`, `CascadeEsdm.SignalR`, `CascadeEsdm.Storage.Azure`, `CascadeEsdm.Storage.CosmosDb`, and `CascadeEsdm.Storage.SqlServer`.
  - Every in-scope assembly must appear in the merged coverage measurement; an absent assembly is a failing result, not an implicit pass.
  - Line coverage is calculated as covered coverable lines divided by valid coverable lines for each assembly after merging coverage from the complete Release test run. The comparison is exact (`covered / valid >= 0.95`); displayed percentages may be rounded for readability, but rounding must never make a below-target assembly pass.
  - Test projects and fixture domains under `tests/` remain excluded from the production denominator.
  - Production changes, if any are needed for testability, must be internal, behavior-preserving, and minimally scoped. Any public API, persisted/wire format, security-relevant, or behavioral change stops the mission for consultation.
  - Local measurement and PR validation must use the same scope list, target, and pass/fail semantics.

## 2. Conceptual plan [core]

- **Strategy:** First make the measurement trustworthy: establish a deterministic merged line-coverage report, prove that test and fixture assemblies are excluded, and ensure every scoped production assembly is represented. Then close coverage gaps assembly by assembly, prioritising low-coverage shared contracts/abstractions and write/read behavior before provider-specific infrastructure gaps. Prefer behavior-focused unit tests near the existing test projects; use existing functional/integration infrastructure where behavior genuinely depends on Cosmos DB, SQL Server, Service Bus, Azurite, or SignalR-adjacent contracts. Treat hard-to-cover production code as a design signal: inspect whether it is dead, defensive, incorrectly factored, or simply missing behavioral tests. Do not hide it through exclusions. Once all local measurements are green, wire the same measurement into PR validation as a deterministic failing gate and verify both the pass and failure logic.
- **Checkpoints:**
  1. Reproducible baseline and measurement harness agreed from evidence: all scoped assemblies either appear in the merged report or the reason they cannot yet appear is understood and bounded.
  2. Contracts, shared kernel, write-model, and read-model assemblies meet the target without production behavior changes.
  3. Infrastructure provider assemblies meet the target, including currently unmeasured logging, SignalR, and Azure Storage assemblies.
  4. PR validation enforces the same per-assembly target; Release build, Release tests, and the medium-risk full local pipeline are green.
- **Slow-mode triggers / decision boundaries:**
  - A coverage gap appears to require production behavior, public API, persisted-format, wire-format, or security-relevant changes.
  - A coverage gap cannot be closed honestly without exclusion attributes/filters or low-value invocation-only tests.
  - The measurement harness requires a new external dependency, a new coverage service, or a change to package/dependency shape.
  - An assembly is absent from measurement because it is never referenced or loaded by any test project and the remedy is not test-only.
  - Existing integration infrastructure cannot exercise a provider honestly, or would require new external cloud resources.

## 3. Success criteria [core]

- **In scope:**
  - Test additions and test-infrastructure improvements under `tests/`.
  - Deterministic coverage measurement/merge/threshold tooling needed to evaluate the exact production scope.
  - PR validation enforcement of the 95% per-assembly line-coverage target.
  - Internal, behavior-preserving production testability corrections only where no honest test-only alternative exists.
  - Documentation updates required by invariant R-8 if shipped behavior or documented public workflows change.
- **Out of scope:**
  - Tooling assemblies: `CascadeEsdm.EventExtractor`, `CascadeEsdm.AIContext`, and `CascadeEsdm.Testing`.
  - Test projects, fixture domains, generated output, package publishing, release automation, and branch-coverage enforcement.
  - Production behavior redesign, provider redesign, public API expansion, security redesign, or persisted/wire format changes.
- **Acceptance properties** (prefer properties and invariants over examples):
  - AC-1: The coverage measurement uses the exact fifteen-assembly production scope in section 1 and excludes all test projects, test fixture domains, and tooling assemblies from the measured denominator.
  - AC-2: Every one of the fifteen in-scope production assemblies is present in the merged Release-mode coverage report and has line coverage greater than or equal to 95%.
  - AC-3: The coverage measurement is deterministic and reproducible locally and in PR validation using the same scope list, merge rules, rounding rules, target, and absent-assembly failure semantics.
  - AC-4: New or changed tests exercise observable behavior with meaningful assertions and follow neighboring xUnit/FluentAssertions and mocking conventions; coverage is not increased by deleting, skipping, weakening, or adding assertionless tests.
  - AC-5: Production behavior, public APIs, namespaces, persisted formats, wire formats, and security behavior remain unchanged. Any internal production testability change is demonstrably behavior-preserving and is explicitly mapped in the delivery evidence.
  - AC-6: PR validation fails when any in-scope assembly is absent or below 95% line coverage and passes when all in-scope assemblies meet the target.
  - AC-7: `dotnet build --configuration Release` and `dotnet test --configuration Release --no-build` pass for the final state.
  - AC-8: The medium-risk full local pipeline `./build-local.ps1` passes for the final state, including package-graph sanity where project or packaging files changed.
- **Preconditions:**
  - Mission Brief approved and activated; mission mentorship pack active.
  - Clean checkout baseline build and tests are green.
  - Docker is available for existing Testcontainers-based functional tests when the full suite runs.
- **Postconditions:**
  - The fifteen scoped production assemblies each meet or exceed 95% line coverage with tests excluded.
  - PR validation enforces the target deterministically.
  - Coverage evidence identifies per-assembly percentages and confirms absent/test/tooling assemblies are handled correctly.
  - No unresolved consultation or open coverage-scope ambiguity remains.
- **Budgets** (latency, cost, time, tokens): no explicit latency, cost, time, or token budget was supplied. The mission must use local tests and existing emulators/containers rather than new paid external services.

## 4. Curated context [core]

- **Touch set:**
  - Files / modules: `src/contracts/**`, `src/shared/**`, `src/write/**`, `src/read/**`, `src/infrastructure/**`, `tests/**`, `eng/**`, `scripts/**`, `build-local.ps1`, `Directory.Build.props`, `tests/Directory.Build.props`, `Cascade.Esdm.slnx`, `.github/workflows/pr-validation.yml`, `.github/workflows/ci-cd.yml`, `docs/**`, `README.md`
  - Domains: contracts, shared-kernel, write-model, read-model, infrastructure-providers, coverage-measurement, test-infrastructure, ci-validation
  - Change classes: test-coverage, test-infrastructure, ci-enforcement, internal-testability-refactor, possible-new-test-project, possible-workflow-change
- **Key files / modules:**
  - `tests/Directory.Build.props` — currently applies assembly-level coverage exclusion to test-side assemblies and carries shared test dependencies.
  - `.github/workflows/pr-validation.yml` — current PR build/test/coverage upload path and the intended enforcement point.
  - `.github/workflows/ci-cd.yml` — current post-merge coverage collection/upload path.
  - `build-local.ps1` — full local verification and package-order pipeline.
  - `Directory.Build.props` and `Cascade.Esdm.slnx` — target framework, project-reference mode, and project inventory.
  - Existing tests under `tests/CascadeEsdm.Contracts.UnitTests`, `tests/CascadeEsdm.SharedKernel.UnitTests`, `tests/CascadeEsdm.WriteModel.Tests`, and `tests/CascadeEsdm.ReadModel.Tests`.
- **Coverage baseline:** local Release run on 2026-12-23 with `dotnet test --configuration Release --verbosity minimal --logger trx --collect:"XPlat Code Coverage" --results-directory artifacts/mb-0009-coverage-baseline`; all tests passed. Percentages below merge duplicate Cobertura reports by assembly/file/line and count a line covered when hit in any report. This is a planning baseline, not yet the accepted final measurement implementation.

  | Assembly | Baseline line coverage | Covered / valid lines | Approximate additional covered lines needed for 95% |
  |---|---:|---:|---:|
  | `CascadeEsdm.Contracts` | 94.02% | 346/368 | 4 |
  | `CascadeEsdm.SharedKernel.Abstractions` | 61.76% | 84/136 | 46 |
  | `CascadeEsdm.SharedKernel` | 83.04% | 93/112 | 14 |
  | `CascadeEsdm.WriteModel.Abstractions` | 68.63% | 70/102 | 27 |
  | `CascadeEsdm.WriteModel` | 89.72% | 567/632 | 34 |
  | `CascadeEsdm.ReadModel.Abstractions` | 83.82% | 347/414 | 47 |
  | `CascadeEsdm.ReadModel` | 93.67% | 799/853 | 12 |
  | `CascadeEsdm.DistributedLocks` | 83.87% | 26/31 | 4 |
  | `CascadeEsdm.Logging.ApplicationInsights` | unmeasured | absent from reports | unknown |
  | `CascadeEsdm.Logging.OpenTelemetry` | unmeasured | absent from reports | unknown |
  | `CascadeEsdm.Messaging.AzureServiceBus` | 83.27% | 219/263 | 31 |
  | `CascadeEsdm.SignalR` | unmeasured | absent from reports | unknown |
  | `CascadeEsdm.Storage.Azure` | unmeasured | absent from reports | unknown |
  | `CascadeEsdm.Storage.CosmosDb` | 86.33% | 423/490 | 43 |
  | `CascadeEsdm.Storage.SqlServer` | 93.41% | 326/349 | 6 |

  The measured subset aggregate is 88.00% (3300/3750), but that aggregate is informational only; the mission target is per assembly and unmeasured assemblies are failures until represented.
- **Largest measured uncovered-file concentrations:** `CosmosContainer.cs` (33 uncovered coverable lines), `CommandExecutorBuilder.cs` (23), `ServiceBusReceiverBuilder.cs` (21), `StringExtensions.cs` (19), `EventApplierBuilder.cs` (14), `SqlServerQueryTranslator.cs` (14), `DefaultSerialisationSettings.cs` (14), `CosmosQueryTranslator.cs` (13), `UnauthorisedException.cs` (12), `ExceptionBase.cs` (12). These are starting hotspots, not a mandate to test files in isolation.
- **Architectural boundaries:**
  - `src/` production packages are the measured scope except `src/tools/**`; `tests/` is evidence-producing test code and fixture domains, never measured production code.
  - Infrastructure providers remain optional packages and must not be pulled into core abstractions merely for coverage.
  - Public package boundaries and project/package reference toggles remain governed by MP-cascade-core invariants.
- **Known gotchas:**
  - Coverlet/XPlat reports only assemblies that are referenced/instrumented/loaded by the executing test projects; currently `CascadeEsdm.Logging.ApplicationInsights`, `CascadeEsdm.Logging.OpenTelemetry`, `CascadeEsdm.SignalR`, and `CascadeEsdm.Storage.Azure` are absent entirely.
  - Multi-targeting can duplicate logically identical source coverage across target frameworks; the final merge rules must be explicit and stable.
  - Fixture domains under `tests/` are not production coverage even though they exercise production-like domain shapes.
  - Testcontainers tests require Docker and can dominate suite duration; unit tests should remain the default where provider interaction is not the behavior under test.
  - Very small assemblies cannot hit every fractional percentage increment; rounding and comparison rules must be fixed before enforcement.
  - `CascadeEsdm.Logging.ApplicationInsights` has a package ID distinct from its assembly name; coverage membership uses assembly names.
- **Mentorship Packs in scope:** `ase/missions/MB-0009/mentorship/MP-MB-0009.md`, derived from `MP-cascade-core@5`.
- **Mentorship rules relied on:** `MP-cascade-core@5#R-1` through `MP-cascade-core@5#R-12`; especially R-5 test conventions, R-6 project registration, R-7 project/package reference toggles, R-8 docs currency, and R-11 no code comments.
- **Workflow Runbook entry point:** `WR-cascade-dotnet@4`; no mission-specific runbook.
- **Examples to follow:** neighboring xUnit tests in the existing test projects; functional/integration patterns in `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests` and `tests/CascadeEsdm.ReadModel.Tests/FunctionalTests`.
- **Data model notes:** no persisted model, wire model, event contract, or storage schema changes are permitted.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** xUnit + FluentAssertions, with NSubstitute or Moq as neighboring tests do; behavior-focused tests at the lowest honest level; existing Testcontainers fixtures only for behavior that genuinely requires provider infrastructure.
- **Areas to avoid:** coverage-only invocation tests, broad mocking that tests the mock rather than the component, production coverage exclusions, snapshotting implementation details where behavior can be asserted directly, and changing production code before exhausting test-only approaches.
- **Do-not-touch APIs:** all shipped public APIs and namespaces unless a future approved Resolution Record explicitly changes this mission.
- **Compatibility constraints:** preserve `netstandard2.1` compatibility where currently required, `UseProjectReferences` behavior, package boundaries, serialization shapes, and existing successful/error-path behavior.
- **Security constraints:** no secrets in tests, workflows, artifacts, or fixture configuration; no change to authentication, claims, tenant handling, or security context behavior.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Inspect coverage scope configuration/source list and merged report assembly inventory | Scope list in committed measurement implementation; report showing test/fixture/tooling exclusion |
| AC-2 | Run the deterministic local coverage command after the complete Release test suite | Per-assembly table proving all fifteen assemblies are present and >=95% line coverage |
| AC-3 | Compare local and CI command/configuration; test absent/below-threshold behavior | Command output or automated negative-path verification showing same semantics and failure on absent/low assembly |
| AC-4 | Review test diff and test inventory; run tests | MRP mapping of significant new/changed tests to behavior; confirmation no meaningful tests were deleted/skipped/weakened |
| AC-5 | Inspect production diff and public surface; run existing and new behavior tests | MRP production-change map, including either “no production diff” or proof each internal diff is behavior-preserving |
| AC-6 | Inspect PR validation workflow; execute gate logic locally and verify CI wiring | Workflow diff/link, local pass output, negative-path failure evidence, and PR validation result |
| AC-7 | WR-cascade-dotnet C-1 and C-2 | Command output referenced in CP/MRP |
| AC-8 | WR-cascade-dotnet C-4, plus C-3 scope when project/packaging files change | `./build-local.ps1` output referenced in CP/MRP |

- **Required checks / test tiers:** WR-cascade-dotnet C-1, C-2, C-3 when csproj/packaging files change, and C-4 at delivery because this is medium-risk test coverage and CI enforcement work.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Test placement, naming, data builders, assertion style, and mocking approach within existing neighboring conventions.
  - Coverage gap ordering and batching, provided mission checkpoints and evidence remain current.
  - Whether to add test-only helper types under existing `tests/` projects; test helpers must not become measured production assemblies.
  - Implementation shape of the deterministic coverage measurement and threshold harness, provided it uses already-available platform/tooling or a repo-owned script and remains identical locally and in PR validation.
  - Internal non-behavioral testability refactors only after documenting why a test-only approach is insufficient; stop if the change becomes behavioral or public.
- **Must escalate** (decision → target role):
  - Any persisted or wire format change → repo owner (WR-cascade-dotnet T-1)
  - Any public package API or namespace change → repo owner (WR-cascade-dotnet T-2)
  - Any new external NuGet dependency or external coverage service/tool dependency → repo owner (WR-cascade-dotnet T-3)
  - Any scope, touch-set, acceptance-property, or conceptual-plan divergence → repo owner (WR-cascade-dotnet T-4)
  - Any security-relevant change → repo owner (WR-cascade-dotnet T-5)
  - Any request to exclude production code from coverage, lower/round the target differently, count tooling/test code, or treat an absent assembly as passing → repo owner
  - Any need for new cloud resources, credentials, paid services, or replacement of existing local emulator/container strategy → repo owner
  - Creation of a new test project or any project-registration/pack-list change whose treatment is ambiguous under MP-cascade-core R-6 → repo owner
- **Forbidden actions:**
  - Adding `ExcludeFromCodeCoverage` or equivalent filters to production-scope code.
  - Deleting, skipping, weakening, or emptying meaningful tests to improve pass rate or runtime.
  - Adding assertionless or intentionally vacuous tests merely to touch lines.
  - Changing production behavior, public API, namespaces, serialized/wire shapes, security behavior, package versions, or package release/publish configuration.
  - Publishing packages, force-pushing/history rewrite, committing secrets, or committing `bin/`, `obj/`, `artifacts/`, or `local-feed/` output.
- **Stop conditions:** any T-n trigger; the target cannot be reached without forbidden coverage gaming; the measurement cannot be made deterministic; Docker/Testcontainers infrastructure is unavailable for required evidence; production behavior must change; or required checks remain red after reasonable fix attempts.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 plus the mission-specific exclusion, rounding, absent-assembly, external-service, low-value-test, and measurement-instability escalations above.
- **Acceptable risk thresholds:** medium because this is new test coverage for existing behavior plus CI enforcement. Risk becomes high immediately if public APIs, persisted/wire formats, security behavior, or shipped package surface must change.

## 8. Version management [core]

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-23 | Initial | — |
| 1 | 2026-12-23 | Status `draft` → `approved` on Tim Genge's explicit selection "Approve MB-0009". Mission mentorship pack activated; execution held pending explicit execution order | — |
| 1 | 2026-12-23 | Status `approved` → `active` on Tim Genge's explicit instruction "Execute mission brief MB-0009." Execution started | — |
| 2 | 2026-12-24 | Added challenge metadata after the first merge-readiness review judged `changes required`; no mission scope, acceptance property, target, or autonomy-envelope change | RR-MB-0009-01 |
| 2 | 2026-12-24 | Status `active` → `done` on Tim Genge's explicit approval of MRP-MB-0009; final acceptance recorded for reviewed implementation commit `aeb196425b803961e99b67b43e2ef3e8ef1aaaf2`, delivery reference https://github.com/tsgenge/cascade/pull/50 | RR-MB-0009-02 |
