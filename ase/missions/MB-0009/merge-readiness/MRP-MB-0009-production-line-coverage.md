---
id: MRP-MB-0009
title: Production assembly line coverage to 95%
mission: MB-0009@2
runbook: WR-cascade-dotnet@4
mission_runbook: none
mentorship: MP-MB-0009@1
mentorship_packs:
  - MP-cascade-core@5
resolutions:
  - RR-MB-0009-01
  - RR-MB-0009-02
challenge_status: changes-required-addressed-accepted
readiness: merge-ready
branch: mb-0009-code-coverage
reviewed_commit: aeb196425b803961e99b67b43e2ef3e8ef1aaaf2
pr: https://github.com/tsgenge/cascade/pull/50
risk_tier: medium
created: 2026-12-24
review_outcome: accepted
review_resolution: RR-MB-0009-02
---

# MRP-MB-0009: Production assembly line coverage to 95%

## Summary [core]

Merge-ready and accepted through RR-MB-0009-02: all 8 acceptance properties have passing evidence on reviewed implementation commit `aeb196425b803961e99b67b43e2ef3e8ef1aaaf2`. The local/CI coverage measurement requires a prepared empty or unique run root, rejects missing manifests and stale Cobertura reports, and passes all fifteen scoped assemblies from a fresh complete Release run. Application Insights tests capture emitted metric/event/exception/operation telemetry, and Service Bus composition tests assert configured client/session options. Final gates are green: C-1 Release build 0 warnings/0 errors, C-2 1037/1037 tests, fresh-run production coverage gate green, medium-risk C-4 green with 18 packages packed, implementation-head PR validation green, and artifact-head PR validation green. No production `.cs` file changed. No open merge blocker remains; closure and merge of https://github.com/tsgenge/cascade/pull/50 are authorized.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| 8522944c4e4cb843d64d9b87ca643c4d724fb0e6 | Tim Genge / challenger review | 2026-12-24 | changes-required | RR-MB-0009-01 | rework completed in `aeb196425b803961e99b67b43e2ef3e8ef1aaaf2`; findings and dispositions recorded in “Case Against Merge” |
| aeb196425b803961e99b67b43e2ef3e8ef1aaaf2 | Tim Genge | 2026-12-24 | accepted | RR-MB-0009-02 | final acceptance gate passed; closure and PR #50 merge authorized |

## Case Against Merge [core]

RR-MB-0009-01 records the challenger review that supplied the case against merge. The findings and dispositions are:

| Challenge | Strongest case against merge | Disposition and evidence | Status |
|---|---|---|---|
| Stale local coverage can mask regressions | A reused recursive Cobertura root could retain earlier hits, so a later partial or lower-coverage run could still pass; the reviewer demonstrated this with a Contracts-only run | `New-ProductionCoverageRun.ps1` refuses non-empty roots and writes a run manifest; `Invoke-ProductionCoverageValidation.ps1` uses a unique root locally; the gate requires the manifest and rejects predated Cobertura timestamps; CI uses the same preparation. Fresh positive evidence is green, and missing-manifest/stale controls exit 1 | addressed |
| Invocation-only telemetry and resolution tests | Application Insights tests asserted only `NotThrow` while telemetry was disabled; Service Bus tests merely resolved objects despite names claiming configured options | Application Insights tests now capture exported OpenTelemetry metrics/log records/activities and assert metric type/name/value, event properties, exception, operation kind, parent context, and on-dispose emission. Service Bus tests assert transport, session idle timeout, and lock-renewal options directly | addressed |
| Formal challenge/governance metadata incomplete | The medium-risk brief and MRP lacked challenge metadata/analysis, and CP queues were stale after artifact push/validation completed | MB-0009@2 records challenge metadata; this MRP carries `challenge_status`, this analysis, and both review rounds; CP-MB-0009 records RR-MB-0009-01 and reconciles `pending_execution` for completed rework | addressed |
| Minor evidence inaccuracies | `git diff --check` was not clean and PR #50 reported stale 1033/1033 evidence | Trailing whitespace is removed; `artifacts/mb-0009-review-diff-check.txt` exits 0. PR evidence is refreshed to 1037/1037 with implementation-head validation green | addressed |

The residual concern is inherent rather than a merge blocker: exact 95% coverage means future production-line additions can fail unless accompanied by meaningful behavioral tests. That is the intended maintenance effect of the mission. No challenge finding remains open; RR-MB-0009-02 records owner acceptance.

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: coverage measurement uses the exact fifteen-assembly production scope and excludes test projects, fixture domains, and tooling assemblies from the measured denominator | Inspect script scope/filtering and final merged-report inventory | `scripts/Test-ProductionCoverage.ps1` hard-codes exactly the fifteen scoped assembly names, merges only those assemblies into denominators, marks test assemblies/fixture domains as invalid input if present, and reports tooling assemblies as ignored. Fresh-run `artifacts/mb-0009-final-production-coverage-summary.json` and `artifacts/mb-0009-final-production-coverage-gate.txt` list all fifteen scoped assemblies, report no test-side assemblies, and ignore only `CascadeEsdm.EventExtractor` and `CascadeEsdm.Testing` | pass |
| AC-2: every scoped assembly is present in merged Release coverage and has line coverage >=95% | Run complete Release coverage measurement and gate | `artifacts/mb-0009-final-production-coverage-summary.json` / gate output from run `0df90d0f299044a880c7b6784148f2d7`: Contracts 359/368 (97.55%), SharedKernel.Abstractions 135/136 (99.26%), SharedKernel 112/112, WriteModel.Abstractions 102/102, WriteModel 622/632 (98.42%), ReadModel.Abstractions 411/414 (99.28%), ReadModel 816/853 (95.66%), DistributedLocks 31/31, Logging.ApplicationInsights 33/33, Logging.OpenTelemetry 44/44, Messaging.AzureServiceBus 259/263 (98.48%), SignalR 64/64, Storage.Azure 58/58, Storage.CosmosDb 473/490 (96.53%), Storage.SqlServer 339/349 (97.13%). Exact integer comparison passes; no assembly is absent | pass |
| AC-3: measurement is deterministic and reproducible locally and in PR validation with same scope, merge, rounding, target, and absent-assembly semantics | Compare script and workflow; execute positive and negative gate paths | The same committed scripts are used locally and by `.github/workflows/pr-validation.yml`; no separate CI implementation exists. `New-ProductionCoverageRun.ps1` refuses a non-empty root and writes `.production-coverage-run.json`; `Invoke-ProductionCoverageValidation.ps1` creates a unique root by default for local measurement; the gate requires a valid manifest and rejects stale Cobertura timestamps before merging by assembly/file/line with exact integer comparison `(covered * 100) >= (valid * 95)`. Fresh local run `0df90d0f299044a880c7b6784148f2d7` passed. Missing-manifest, stale-report, absent-assembly, and below-threshold controls all exit 1 (`artifacts/mb-0009-final-coverage-{missing,stale,absent,below}-negative.txt`). `artifacts/mb-0009-final-local-ci-coverage-comparison.txt` shows exact local/CI agreement for every scoped assembly on implementation-head run `51636692769` | pass |
| AC-4: new/changed tests exercise observable behavior with meaningful assertions and do not delete, skip, weaken, or add assertionless tests | Review test diff/inventory and run full suite | `artifacts/mb-0009-review-test-inventory.txt`: 30 test-side files changed; 27 added, 3 modified, 0 deleted; 3519 insertions and no test deletion. Significant behavior mapping includes serialization defaults; shared/write exception and value-object contracts; service validation and reflection helpers; command response/action behavior; assembly scanning; event-stream publisher options; keyed/unkeyed Service Bus sender/receiver composition; deterministic Service Bus Complete/Abandon/DeadLetter settlement dispatch and unsupported-action guards; distributed lock behavior; query configuration/handler validation and Cosmos/SQL translation guards; projection decorators; Cosmos storage/container document behavior; Azure Table operations; Application Insights/OpenTelemetry telemetry behavior; SignalR registration/grouped notification payload behavior. Rework specifically strengthened Application Insights tests to capture emitted OpenTelemetry metric/event/exception/operation telemetry including on-dispose behavior, and Service Bus tests to assert configured transport/session/lock-renewal options. Full Release suite passes 1037/1037 | pass |
| AC-5: production behavior, public APIs, namespaces, persisted formats, wire formats, and security behavior remain unchanged; internal production testability changes are behavior-preserving and mapped | Inspect production diff/project metadata and run behavior suite | `artifacts/mb-0009-review-production-diff.txt`: zero production `.cs` files changed. Only three production csproj files gained `InternalsVisibleTo` metadata: OpenTelemetry and SignalR expose internal composition/logging types to `CascadeEsdm.ReadModel.Tests`; Azure Storage additionally exposes internals to strong-named `DynamicProxyGenAssembly2` so NSubstitute can proxy Azure SDK response types. These attributes do not change runtime behavior, public API, package dependencies, namespaces, serialization, wire shape, or security decisions. Full behavioral suite and package pipeline pass | pass |
| AC-6: PR validation fails when any scoped assembly is absent or below 95% and passes when all meet target | Inspect workflow; execute positive/negative gate logic; capture PR run | `.github/workflows/pr-validation.yml` prepares a fresh root with `New-ProductionCoverageRun.ps1`, writes complete-suite coverage there, invokes the same gate before artifact upload, and includes the hidden run manifest in uploaded evidence. Fresh local positive gate exits 0 with all fifteen passing. Missing-manifest, stale-report, absent, and below-threshold inputs all exit 1. Historical run `51478428901` failed closed as designed at 247/263 Service Bus lines; corrected run `51482959293` passed; rework implementation run `51636692769` passed build, all 1037 tests, and the fresh-root coverage gate. The downloaded CI artifact retained `.production-coverage-run.json` and independently passed the same gate locally (`artifacts/mb-0009-final-ci-artifact-gate.txt`) | pass |
| AC-7: `dotnet build --configuration Release` and `dotnet test --configuration Release --no-build` pass | C-1/C-2 | `artifacts/mb-0009-final-c1-build.log`: build succeeded, 0 warnings, 0 errors. `artifacts/mb-0009-final-c2-tests.log`: Contracts 129/129, EventExtractor 100/100, SharedKernel 56/56, ReadModel 422/422, WriteModel 330/330; total 1037/1037 | pass |
| AC-8: medium-risk full local pipeline `./build-local.ps1` passes, including package-graph sanity where project files changed | C-4 plus package-order inspection | `artifacts/mb-0009-review-c4-build-local.log`: `powershell -NoProfile -ExecutionPolicy Bypass -File build-local.ps1 -Version 1.0.0-mb0009-review` exited 0 after restore, tests, and packing. All 18 scripted projects report packed successfully. The package-reference pack path exercises the csproj/package-graph sanity required for touched project files | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release` | Pass: 0 warnings, 0 errors | `artifacts/mb-0009-final-c1-build.log` |
| C-2 | `dotnet test --configuration Release --no-build` | Pass: 1037/1037 | `artifacts/mb-0009-final-c2-tests.log` |
| Fresh local coverage validation | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Invoke-ProductionCoverageValidation.ps1` | Pass: exit 0; 1037/1037 tests; seven Cobertura reports discovered; all fifteen assemblies pass | `artifacts/mb-0009-final-coverage-validation.log` |
| Positive coverage gate output | `scripts/Test-ProductionCoverage.ps1` against the fresh prepared run root | Pass: exit 0; coverage run `0df90d0f299044a880c7b6784148f2d7`; exact per-assembly comparison green | `artifacts/mb-0009-final-production-coverage-gate.txt` |
| Negative missing-manifest gate | same script against `artifacts/mb-0009-negative-control-missing` | Pass as negative control: exit 1 because the run manifest is absent | `artifacts/mb-0009-final-coverage-missing-negative.txt` |
| Negative stale-report gate | same script against `artifacts/mb-0009-negative-control-stale` | Pass as negative control: exit 1 because the Cobertura timestamp predates the prepared run | `artifacts/mb-0009-final-coverage-stale-negative.txt` |
| Negative absent-assembly gate | same script against `artifacts/mb-0009-negative-control-absent` | Pass as negative control: exit 1; absent and low assemblies fail | `artifacts/mb-0009-final-coverage-absent-negative.txt` |
| Negative below-threshold gate | same script against `artifacts/mb-0009-negative-control-below` | Pass as negative control: exit 1; complete fresh input with SignalR hits deliberately zeroed measures SignalR 0/64 | `artifacts/mb-0009-final-coverage-below-negative.txt` |
| C-3/C-4 | `powershell -NoProfile -ExecutionPolicy Bypass -File build-local.ps1 -Version 1.0.0-mb0009-review` | Pass: exit 0; tests green; all 18 projects packed through package-reference path | `artifacts/mb-0009-review-c4-build-local.log` |
| Whitespace hygiene | `git diff --check` | Pass: exit 0 | `artifacts/mb-0009-review-diff-check.txt` |
| PR validation, initial implementation head | GitHub Actions run `51478428901` | Failed closed as designed: Service Bus coverage 247/263 was below exact threshold | https://github.com/tsgenge/cascade/actions/runs/51478428901 |
| PR validation, corrected implementation head | GitHub Actions run `51482959293` | Pass: build green; 1037/1037 tests; coverage gate green; Service Bus 259/263 | https://github.com/tsgenge/cascade/actions/runs/51482959293 |
| PR validation, rework implementation head | GitHub Actions run `51636692769` | Pass: build green; 1037/1037 tests; fresh-root coverage gate green | https://github.com/tsgenge/cascade/actions/runs/51636692769 |
| PR validation, pre-closure artifact head | GitHub Actions run `51639326827` | Pass: build green; 1037/1037 tests; fresh-root coverage gate green on ASE-only artifact head `064e85b` | https://github.com/tsgenge/cascade/actions/runs/51639326827 |
| Local/CI coverage reproducibility | Compare local and downloaded CI summaries | Pass: all fifteen assembly metrics exactly match locally and in CI | `artifacts/mb-0009-final-local-ci-coverage-comparison.txt` |
| Downloaded CI artifact gate rerun | `scripts/Test-ProductionCoverage.ps1` against `artifacts/pr50-ci-artifact-final/artifacts/pr-validation-coverage` | Pass: exit 0; uploaded hidden manifest present and all fifteen assemblies pass | `artifacts/mb-0009-final-ci-artifact-gate.txt` |
| Orchestrator failure propagation | nested PowerShell exit/throw controls | Pass: local orchestrator cannot silently convert gate failure/throw into exit 0 | `artifacts/mb-0009-final-orchestrator-exit-propagation.txt` |

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** final Release build reports 0 warnings/0 errors; `git diff --check` exits 0 (`artifacts/mb-0009-review-diff-check.txt`).
- **Docs currency:** MP-cascade-core R-8 is satisfied without docs edits because no shipped public API, package/dependency graph, namespace, or behavior described in docs changed.
- **Complexity signals:** production implementation is unchanged; the mission adds tests plus repo-owned coverage preparation, orchestration, and gate scripts and one workflow enforcement path.
- **Change coherence:** touch set remains within approved mission scope: tests, coverage script, PR workflow, mission artifacts, and three internal-testability csproj metadata changes.
- **Style adherence:** tests use xUnit + FluentAssertions with NSubstitute/Moq consistent with neighboring tests; no code comments were added; file-scoped namespaces and existing composition/test layout conventions are preserved.
- **Dependency hygiene:** no new external NuGet package dependency was added. Test project references to existing sibling infrastructure packages are project references only and do not alter shipped package dependency direction.

## 4. Rationale, trade-offs, and dependency disclosures [core]

- **What was done:** created a deterministic Cobertura merge/gate script; filled coverage gaps with behavior-focused tests in existing test projects; referenced previously unmeasured infrastructure packages from `CascadeEsdm.ReadModel.Tests`; added narrow internals visibility metadata where internal behavior could not otherwise be tested without public API expansion; wired the same gate into PR validation; hardened measurement freshness after review; and strengthened telemetry/Service Bus behavior assertions.
- **Why this approach:** it satisfies the exact measurement semantics without a new external coverage dependency or new test project, preserves all production behavior and package boundaries, and makes the gate fail deterministically rather than relying on informational Codecov inspection.
- **Internals visibility rationale:** OpenTelemetry and SignalR composition/types are internal by design. Azure Storage uses internal Azure SDK response types in paths best verified through substitution. Changing those types to public API solely for coverage would violate the no-public-api-change constraint and enlarge shipped surface; `InternalsVisibleTo` is the smaller behavior-preserving testability seam. The strong-named `DynamicProxyGenAssembly2` key is required because Azure.Core is strong-named.
- **No rounding up or stale inheritance:** the script compares integer line counts directly. This matters in small assemblies and prevents a displayed 95.00% rounded value from masking a below-target ratio. The manifest/timestamp contract prevents a reused root from inheriting historical hits.
- **Alternatives rejected:** informational Codecov-only enforcement, external ReportGenerator/dotnet-coverage tooling, a coverage console project, a new infrastructure test project, production coverage exclusions/filters, assertionless invocation tests, and weakening/removing existing tests. Rationale is carried in CP-MB-0009.
- **Dependency disclosure:** no new external dependency. `Testcontainers.CosmosDb` was already present in `CascadeEsdm.ReadModel.Tests` before this mission; no package identity or version changed.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Reproducible baseline and measurement harness agreed from evidence | yes | review required freshness hardening | `scripts/New-ProductionCoverageRun.ps1`, `scripts/Invoke-ProductionCoverageValidation.ps1`, and `scripts/Test-ProductionCoverage.ps1`; RR-MB-0009-01; baseline and positive/negative evidence in CP |
| 2. Contracts, shared kernel, write-model, and read-model assemblies meet target without production behavior changes | yes | none | coverage table and full suite evidence |
| 3. Infrastructure provider assemblies meet target, including previously unmeasured logging, SignalR, and Azure Storage assemblies | yes | used existing ReadModel test project rather than a new test project | explicitly allowed/preferred to avoid R-6 ambiguity |
| 4. PR validation enforces same per-assembly target; Release build/tests/full local pipeline green | yes | first CI run exposed nondeterministic Service Bus coverage; deterministic settlement tests added; review then required fresh-run protection and stronger behavior assertions | rework run `51636692769` passed and is recorded in verification evidence |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Initial deterministic gate against baseline coverage | Failed as expected | measured subset aggregate 88.00%; four scoped infrastructure assemblies absent | `artifacts/mb-0009-script-first-run.txt` |
| Coverage measurement through external tooling | Rejected before implementation | would create T-3 external-tool dependency | CP dead-end table |
| New infrastructure test project | Rejected before implementation | project-registration ambiguity under R-6; existing test projects sufficient | CP dead-end table |
| NSubstitute proxying Azure `NullableResponse<EmbeddedEntity>` | Initially failed because the entity is internal and Azure.Core is strong-named | proxy generation required strong-named friend access | fixed by `InternalsVisibleTo DynamicProxyGenAssembly2` with public key in Storage.Azure csproj |
| Test batching through per-project coverage unions | Passed | final exact CI-shaped gate all fifteen pass | `artifacts/mb-0009-final-production-coverage-summary.json` |
| Absent and low-threshold negative inputs | Both fail closed | exit 1 in both controls | negative evidence logs |
| Initial GitHub PR validation | Failed closed as designed | Service Bus measured 247/263 (93.92%) in Ubuntu CI because local dead-letter coverage depended on emulator behavior | run `51478428901`; downloaded artifact under `artifacts/pr50-ci-artifact` |
| Deterministic Service Bus settlement tests | Passed locally | filtered coverage shows receiver Complete/Abandon/DeadLetter lines hit without emulator timing; final union 259/263 | `artifacts/mb-0009-coverage-asb-check`; commit `8522944` |
| Reused-root stale coverage reproduction | Confirmed as a real local-gate hazard before rework | a partial Contracts-only input could inherit prior reports when the root was reused | reviewer reproduction; RR-MB-0009-01 |
| Freshness manifest plus stale-report control | Passed after rework | missing manifest and predated Cobertura input both exit 1 | `artifacts/mb-0009-final-coverage-missing-negative.txt`; `artifacts/mb-0009-final-coverage-stale-negative.txt` |
| Classic Application Insights `ITelemetryChannel` capture | Rejected as unavailable in Microsoft.ApplicationInsights 3.2.0 | package is an OpenTelemetry shim and does not expose the classic channel extensibility point | CP dead-end/exploration notes |
| OpenTelemetry exporter telemetry capture | Passed | metrics, custom events, exceptions, and operation activities are captured and asserted including dispose behavior | `tests/CascadeEsdm.ReadModel.Tests/UnitTests/Logging/ApplicationInsightsLoggerTests.cs` |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: build-log
    pointer: artifacts/mb-0009-final-c1-build.log
    access: internal
  - id: E-2
    type: test-run
    pointer: artifacts/mb-0009-final-c2-tests.log
    access: internal
  - id: E-3
    type: coverage-test-run
    pointer: artifacts/mb-0009-final-coverage-validation.log
    access: internal
  - id: E-4
    type: coverage-gate
    pointer: artifacts/mb-0009-final-production-coverage-gate.txt
    access: internal
  - id: E-5
    type: coverage-summary
    pointer: artifacts/mb-0009-final-production-coverage-summary.json
    access: internal
  - id: E-6
    type: negative-control
    pointer: artifacts/mb-0009-final-coverage-absent-negative.txt
    access: internal
  - id: E-7
    type: negative-control
    pointer: artifacts/mb-0009-final-coverage-below-negative.txt
    access: internal
  - id: E-8
    type: package-pipeline
    pointer: artifacts/mb-0009-review-c4-build-local.log
    access: internal
  - id: E-9
    type: production-diff
    pointer: artifacts/mb-0009-review-production-diff.txt
    access: internal
  - id: E-10
    type: test-inventory
    pointer: artifacts/mb-0009-review-test-inventory.txt
    access: internal
  - id: E-11
    type: ci-negative-control
    pointer: https://github.com/tsgenge/cascade/actions/runs/51478428901
    access: github
  - id: E-12
    type: ci-run
    pointer: https://github.com/tsgenge/cascade/actions/runs/51482959293
    access: github
  - id: E-13
    type: local-ci-comparison
    pointer: artifacts/mb-0009-final-local-ci-coverage-comparison.txt
    access: internal
  - id: E-14
    type: negative-control
    pointer: artifacts/mb-0009-final-coverage-missing-negative.txt
    access: internal
  - id: E-15
    type: negative-control
    pointer: artifacts/mb-0009-final-coverage-stale-negative.txt
    access: internal
  - id: E-16
    type: whitespace-check
    pointer: artifacts/mb-0009-review-diff-check.txt
    access: internal
  - id: E-17
    type: ci-run
    pointer: https://github.com/tsgenge/cascade/actions/runs/51636692769
    access: github
  - id: E-18
    type: review-resolution
    pointer: ase/missions/MB-0009/resolutions/RR-MB-0009-01-merge-review-changes-required.md
    access: repo
  - id: E-19
    type: ci-artifact-gate
    pointer: artifacts/mb-0009-final-ci-artifact-gate.txt
    access: internal
  - id: E-20
    type: orchestrator-exit-control
    pointer: artifacts/mb-0009-final-orchestrator-exit-propagation.txt
    access: internal
  - id: E-21
    type: ci-run
    pointer: https://github.com/tsgenge/cascade/actions/runs/51639326827
    access: github
  - id: E-22
    type: review-resolution
    pointer: ase/missions/MB-0009/resolutions/RR-MB-0009-02-merge-review-accept.md
    access: repo
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0009@2
- **Workflow Runbook:** WR-cascade-dotnet@4
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0009@1, derived from MP-cascade-core@5
- **Resolution Records:** RR-MB-0009-01, RR-MB-0009-02
- **Consultation Request Packs raised:** none
- **Implementation commits:** `98b2497` through `aeb1964`; continuity checkpoint `b2356be`; review records `082e441` and `98c1c40`
- **Key tool outputs / logs / traces:** final C-1/C-2/C-4 logs, fresh coverage validation output, positive/missing/stale/absent/below gate logs, downloaded-CI-artifact rerun, orchestrator propagation control, production diff, test inventory, and whitespace check under ignored `artifacts/`

## 9. Risk and rollout plan [core]

- **Blast radius:** broad test coverage across the repository, but near-zero production runtime blast radius because no production `.cs` file changed. The workflow now has enforcement power and can block future PRs when production coverage regresses or a scoped assembly disappears.
- **Backward compatibility:** fully preserved. No public API, package dependency, namespace, persisted format, wire format, security behavior, or runtime behavior changes.
- **Rollout steps:** independent PR validation is captured and green; review the diff and this MRP, then merge through the normal repository process after owner judgment. No migration, package publish, or consumer action is part of this mission.
- **Rollback plan:** revert implementation commits `98b2497` through `aeb1964` and the workflow enforcement commit if regression is discovered before merge. Generated local packages must not be published.
- **Open risks:** no acceptance or merge blocker remains. Coverage margins are intentionally exact rather than inflated; `Messaging.AzureServiceBus` passes at 259/263, so future production line additions require corresponding behavioral tests. This is a maintenance consequence of the mission, not a correctness defect.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets were added. Test connection strings use emulator-only values; local logs may contain Testcontainers-generated emulator connection strings. `include-hidden-files` is scoped to CI test/coverage artifact upload so `.production-coverage-run.json` remains available for independent reruns; that manifest contains only schema, run ID, and timestamp metadata.
- **Data-handling constraints:** no production data, migration, persisted schema, event format, or wire format is involved.
- **Retention expectations:** ASE artifacts remain in repo; command-output logs are local ignored evidence and can be regenerated using the commands above. Local `.nupkg` output is ignored evidence only and must not be published under this mission.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new.
- **Compatibility notes:** `netstandard2.1` compatibility and the project/package reference toggle are preserved; the full package-reference pack pipeline passes. PR validation now requires Docker-backed tests plus coverage measurement to pass on Ubuntu.
- **Recommended sequencing:** review/merge independently after the PR validation result and owner judgment. Future production additions should include tests in the same commit because the gate is exact per assembly.
- **Flags:** none.
