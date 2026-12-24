---
id: MRP-MB-0009
title: Production assembly line coverage to 95%
mission: MB-0009@1
runbook: WR-cascade-dotnet@4
mission_runbook: none
mentorship: MP-MB-0009@1
mentorship_packs:
  - MP-cascade-core@5
resolutions: []
readiness: code-complete
branch: mb-0009-code-coverage
reviewed_commit: 8522944c4e4cb843d64d9b87ca643c4d724fb0e6
pr: https://github.com/tsgenge/cascade/pull/50
risk_tier: medium
created: 2026-12-24
review_outcome: pending
review_resolution: none
---

# MRP-MB-0009: Production assembly line coverage to 95%

## Summary [core]

Code-complete locally: all fifteen scoped production assemblies are present in the merged Release coverage measurement and pass the exact 95% per-assembly line-coverage gate. The final local gates are green: C-1 Release build 0 warnings/0 errors, C-2 1037/1037 tests, the exact CI-shaped coverage run plus production gate green, and medium-risk C-4 green with all 18 packages packed. No production `.cs` file changed; production behavior, public API, namespaces, persisted formats, wire formats, dependencies, and security behavior remain unchanged. The only production-project changes are behavior-preserving `InternalsVisibleTo` testability metadata in three infrastructure csproj files.

PR validation now executes the same repo-owned gate. The first independent GitHub run `51478428901` correctly failed the coverage gate on the prior head because `Messaging.AzureServiceBus` measured 247/263 there; deterministic settlement unit tests now cover that dispatch without relying on emulator timing. Independent validation of corrected implementation commit `8522944c4e4cb843d64d9b87ca643c4d724fb0e6` passed at https://github.com/tsgenge/cascade/actions/runs/51482959293: 1037/1037 tests passed and the same coverage gate passed. Local and CI assembly metrics match exactly for all fifteen assemblies, including Messaging.AzureServiceBus at 259/263. Decision needed: repo-owner judgment of `accept`, `changes required`, or `reject` on https://github.com/tsgenge/cascade/pull/50.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| 8522944c4e4cb843d64d9b87ca643c4d724fb0e6 | pending | pending | pending | none | awaiting explicit repo-owner merge-readiness judgment |

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: coverage measurement uses the exact fifteen-assembly production scope and excludes test projects, fixture domains, and tooling assemblies from the measured denominator | Inspect script scope/filtering and final merged-report inventory | `scripts/Test-ProductionCoverage.ps1` hard-codes exactly the fifteen scoped assembly names, merges only those assemblies into denominators, marks test assemblies/fixture domains as invalid input if present, and reports tooling assemblies as ignored. Final `artifacts/mb-0009-pr-coverage-gate-output.txt` lists all fifteen scoped assemblies, reports no test-side assemblies, and ignores only `CascadeEsdm.EventExtractor` and `CascadeEsdm.Testing` | pass |
| AC-2: every scoped assembly is present in merged Release coverage and has line coverage >=95% | Run complete Release coverage measurement and gate | `artifacts/pr-validation-coverage-summary.json` / gate output: Contracts 359/368 (97.55%), SharedKernel.Abstractions 135/136 (99.26%), SharedKernel 112/112, WriteModel.Abstractions 102/102, WriteModel 622/632 (98.42%), ReadModel.Abstractions 411/414 (99.28%), ReadModel 816/853 (95.66%), DistributedLocks 31/31, Logging.ApplicationInsights 33/33, Logging.OpenTelemetry 44/44, Messaging.AzureServiceBus 259/263 (98.48%), SignalR 64/64, Storage.Azure 58/58, Storage.CosmosDb 473/490 (96.53%), Storage.SqlServer 339/349 (97.13%). Exact integer comparison passes; no assembly is absent | pass |
| AC-3: measurement is deterministic and reproducible locally and in PR validation with same scope, merge, rounding, target, and absent-assembly semantics | Compare script and workflow; execute positive and negative gate paths | The same committed `scripts/Test-ProductionCoverage.ps1` is invoked locally and by `.github/workflows/pr-validation.yml`; no separate CI implementation exists. The script merges by assembly/file/line and uses exact integer comparison `(covered * 100) >= (valid * 95)`. Local exact CI-shaped run passed. `artifacts/mb-0009-coverage-absent-negative.txt` exits 1 for absent assemblies; `artifacts/mb-0009-coverage-below-negative.txt` exits 1 for below-threshold SignalR input. The first real CI run also failed closed when Service Bus coverage measured below target; the corrected implementation run passed. `artifacts/mb-0009-local-ci-coverage-comparison.txt` shows exact local/CI agreement for every scoped assembly | pass |
| AC-4: new/changed tests exercise observable behavior with meaningful assertions and do not delete, skip, weaken, or add assertionless tests | Review test diff/inventory and run full suite | `artifacts/mb-0009-test-inventory.txt`: 30 test-side files changed; 27 added, 3 modified, 0 deleted; 3332 insertions and no test deletion. Significant behavior mapping: serialization defaults; shared/write exception and value-object contracts; service validation and reflection helpers; command response/action behavior; assembly scanning; event-stream publisher options; keyed/unkeyed Service Bus sender/receiver composition; deterministic Service Bus Complete/Abandon/DeadLetter settlement dispatch and unsupported-action guards; distributed lock behavior; query configuration/handler validation and Cosmos/SQL translation guards; projection decorators; Cosmos storage/container document behavior; Azure Table operations; Application Insights/OpenTelemetry telemetry behavior; SignalR registration/grouped notification payload behavior. Focused static inventory found assertion tokens in every added/changed test file; full Release suite passes 1037/1037 | pass |
| AC-5: production behavior, public APIs, namespaces, persisted formats, wire formats, and security behavior remain unchanged; internal production testability changes are behavior-preserving and mapped | Inspect production diff/project metadata and run behavior suite | `artifacts/mb-0009-production-diff.txt`: zero production `.cs` files changed. Only three production csproj files gained `InternalsVisibleTo` metadata: OpenTelemetry and SignalR expose internal composition/logging types to `CascadeEsdm.ReadModel.Tests`; Azure Storage additionally exposes internals to strong-named `DynamicProxyGenAssembly2` so NSubstitute can proxy Azure SDK response types. These attributes do not change runtime behavior, public API, package dependencies, namespaces, serialization, wire shape, or security decisions. Full behavioral suite and package pipeline pass | pass |
| AC-6: PR validation fails when any scoped assembly is absent or below 95% and passes when all meet target | Inspect workflow; execute positive/negative gate logic; capture PR run | `.github/workflows/pr-validation.yml` now writes complete-suite coverage to `artifacts/pr-validation-coverage` and invokes the same script before artifact upload. Local positive gate exits 0 with all fifteen passing. Negative absent and below-threshold inputs exit 1. First GitHub run `51478428901` failed the gate as designed at 247/263 Service Bus lines; corrected run `51482959293` passed build, all 1037 tests, and the coverage gate with Service Bus at 259/263 | pass |
| AC-7: `dotnet build --configuration Release` and `dotnet test --configuration Release --no-build` pass | C-1/C-2 | `artifacts/mb-0009-final-c1-build.log`: build succeeded, 0 warnings, 0 errors. `artifacts/mb-0009-final-c2-tests.log`: Contracts 129/129, EventExtractor 100/100, SharedKernel 56/56, ReadModel 422/422, WriteModel 330/330; total 1037/1037 | pass |
| AC-8: medium-risk full local pipeline `./build-local.ps1` passes, including package-graph sanity where project files changed | C-4 plus package-order inspection | `artifacts/mb-0009-final-c4-build-local.log`: `powershell -NoProfile -ExecutionPolicy Bypass -File build-local.ps1 -Version 1.0.0-mb0009` exited 0 after restore, tests, and packing. All 18 scripted projects report packed successfully and eighteen `1.0.0-mb0009` packages exist. The package-reference pack path exercises the csproj/package-graph sanity required for touched project files | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release` | Pass: 0 warnings, 0 errors | `artifacts/mb-0009-final-c1-build.log` |
| C-2 | `dotnet test --configuration Release --no-build` | Pass: 1037/1037 | `artifacts/mb-0009-final-c2-tests.log` |
| CI-shaped coverage test run | `dotnet test --configuration Release --no-build --verbosity normal --logger trx --collect:"XPlat Code Coverage" --results-directory artifacts/pr-validation-coverage` | Pass: 1037/1037; nine Cobertura reports discovered and merged | `artifacts/mb-0009-full-ci-test-output.txt` |
| Positive coverage gate | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Test-ProductionCoverage.ps1 -CoverageRoot artifacts/pr-validation-coverage -OutputJsonPath artifacts/pr-validation-coverage-summary.json` | Pass: exit 0; all fifteen scoped assemblies pass | `artifacts/mb-0009-pr-coverage-gate-output.txt` |
| Negative absent-assembly gate | same script against `artifacts/mb-0009-coverage-contracts-current` | Pass as negative control: exit 1; absent and low assemblies fail | `artifacts/mb-0009-coverage-absent-negative.txt` |
| Negative below-threshold gate | same script against `artifacts/mb-0009-coverage-union-check` | Pass as negative control: exit 1; SignalR 34.38% fails | `artifacts/mb-0009-coverage-below-negative.txt` |
| C-3/C-4 | `powershell -NoProfile -ExecutionPolicy Bypass -File build-local.ps1 -Version 1.0.0-mb0009` | Pass: exit 0; tests green; all 18 projects packed through package-reference path | `artifacts/mb-0009-final-c4-build-local.log` |
| PR validation, initial implementation head | GitHub Actions run `51478428901` | Failed closed as designed: Service Bus coverage 247/263 was below exact threshold | https://github.com/tsgenge/cascade/actions/runs/51478428901 |
| PR validation, corrected implementation head | GitHub Actions run `51482959293` | Pass: build green; 1037/1037 tests; coverage gate green; Service Bus 259/263 | https://github.com/tsgenge/cascade/actions/runs/51482959293 |
| Local/CI coverage reproducibility | Compare local and downloaded CI summaries | Pass: all fifteen assembly metrics exactly match locally and in CI | `artifacts/mb-0009-local-ci-coverage-comparison.txt` |

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** final Release build reports 0 warnings/0 errors; `git diff --check` is clean.
- **Complexity signals:** production implementation is unchanged; the mission adds tests plus one repo-owned measurement script and one workflow enforcement step.
- **Change coherence:** touch set remains within approved mission scope: tests, coverage script, PR workflow, mission artifacts, and three internal-testability csproj metadata changes.
- **Style adherence:** tests use xUnit + FluentAssertions with NSubstitute/Moq consistent with neighboring tests; no code comments were added; file-scoped namespaces and existing composition/test layout conventions are preserved.
- **Dependency hygiene:** no new external NuGet package dependency was added. Test project references to existing sibling infrastructure packages are project references only and do not alter shipped package dependency direction.

## 4. Rationale, trade-offs, and dependency disclosures [core]

- **What was done:** created a deterministic Cobertura merge/gate script; filled coverage gaps with behavior-focused tests in existing test projects; referenced previously unmeasured infrastructure packages from `CascadeEsdm.ReadModel.Tests`; added narrow internals visibility metadata where internal behavior could not otherwise be tested without public API expansion; wired the same gate into PR validation.
- **Why this approach:** it satisfies the exact measurement semantics without a new external coverage dependency or new test project, preserves all production behavior and package boundaries, and makes the gate fail deterministically rather than relying on informational Codecov inspection.
- **Internals visibility rationale:** OpenTelemetry and SignalR composition/types are internal by design. Azure Storage uses internal Azure SDK response types in paths best verified through substitution. Changing those types to public API solely for coverage would violate the no-public-api-change constraint and enlarge shipped surface; `InternalsVisibleTo` is the smaller behavior-preserving testability seam. The strong-named `DynamicProxyGenAssembly2` key is required because Azure.Core is strong-named.
- **No rounding up:** the script compares integer line counts directly. This matters in small assemblies and prevents a displayed 95.00% rounded value from masking a below-target ratio.
- **Alternatives rejected:** informational Codecov-only enforcement, external ReportGenerator/dotnet-coverage tooling, a coverage console project, a new infrastructure test project, production coverage exclusions/filters, assertionless invocation tests, and weakening/removing existing tests. Rationale is carried in CP-MB-0009.
- **Dependency disclosure:** no new external dependency. `Testcontainers.CosmosDb` was already present in `CascadeEsdm.ReadModel.Tests` before this mission; no package identity or version changed.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Reproducible baseline and measurement harness agreed from evidence | yes | none | `scripts/Test-ProductionCoverage.ps1`; baseline and negative evidence in CP |
| 2. Contracts, shared kernel, write-model, and read-model assemblies meet target without production behavior changes | yes | none | coverage table and full suite evidence |
| 3. Infrastructure provider assemblies meet target, including previously unmeasured logging, SignalR, and Azure Storage assemblies | yes | used existing ReadModel test project rather than a new test project | explicitly allowed/preferred to avoid R-6 ambiguity |
| 4. PR validation enforces same per-assembly target; Release build/tests/full local pipeline green | yes | first CI run exposed nondeterministic Service Bus coverage; deterministic settlement tests added | corrected run `51482959293` passed and is recorded in verification evidence |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Initial deterministic gate against baseline coverage | Failed as expected | measured subset aggregate 88.00%; four scoped infrastructure assemblies absent | `artifacts/mb-0009-script-first-run.txt` |
| Coverage measurement through external tooling | Rejected before implementation | would create T-3 external-tool dependency | CP dead-end table |
| New infrastructure test project | Rejected before implementation | project-registration ambiguity under R-6; existing test projects sufficient | CP dead-end table |
| NSubstitute proxying Azure `NullableResponse<EmbeddedEntity>` | Initially failed because the entity is internal and Azure.Core is strong-named | proxy generation required strong-named friend access | fixed by `InternalsVisibleTo DynamicProxyGenAssembly2` with public key in Storage.Azure csproj |
| Test batching through per-project coverage unions | Passed | final exact CI-shaped gate all fifteen pass | `artifacts/pr-validation-coverage-summary.json` |
| Absent and low-threshold negative inputs | Both fail closed | exit 1 in both controls | negative evidence logs |
| Initial GitHub PR validation | Failed closed as designed | Service Bus measured 247/263 (93.92%) in Ubuntu CI because local dead-letter coverage depended on emulator behavior | run `51478428901`; downloaded artifact under `artifacts/pr50-ci-artifact` |
| Deterministic Service Bus settlement tests | Passed locally | filtered coverage shows receiver Complete/Abandon/DeadLetter lines hit without emulator timing; final union 259/263 | `artifacts/mb-0009-coverage-asb-check`; commit `8522944` |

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
    pointer: artifacts/mb-0009-full-ci-test-output.txt
    access: internal
  - id: E-4
    type: coverage-gate
    pointer: artifacts/mb-0009-pr-coverage-gate-output.txt
    access: internal
  - id: E-5
    type: coverage-summary
    pointer: artifacts/pr-validation-coverage-summary.json
    access: internal
  - id: E-6
    type: negative-control
    pointer: artifacts/mb-0009-coverage-absent-negative.txt
    access: internal
  - id: E-7
    type: negative-control
    pointer: artifacts/mb-0009-coverage-below-negative.txt
    access: internal
  - id: E-8
    type: package-pipeline
    pointer: artifacts/mb-0009-final-c4-build-local.log
    access: internal
  - id: E-9
    type: production-diff
    pointer: artifacts/mb-0009-production-diff.txt
    access: internal
  - id: E-10
    type: test-inventory
    pointer: artifacts/mb-0009-test-inventory.txt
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
    pointer: artifacts/mb-0009-local-ci-coverage-comparison.txt
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0009@1
- **Workflow Runbook:** WR-cascade-dotnet@4
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0009@1, derived from MP-cascade-core@5
- **Resolution Records:** none
- **Consultation Request Packs raised:** none
- **Implementation commits:** `98b2497` through `8522944`; continuity checkpoint `b2356be`
- **Key tool outputs / logs / traces:** final C-1/C-2/C-4 logs, exact CI-shaped coverage output, positive/negative gate logs, production diff and test inventory under ignored `artifacts/`

## 9. Risk and rollout plan [core]

- **Blast radius:** broad test coverage across the repository, but near-zero production runtime blast radius because no production `.cs` file changed. The workflow now has enforcement power and can block future PRs when production coverage regresses or a scoped assembly disappears.
- **Backward compatibility:** fully preserved. No public API, package dependency, namespace, persisted format, wire format, security behavior, or runtime behavior changes.
- **Rollout steps:** independent PR validation is captured and green; review the diff and this MRP, then merge through the normal repository process after owner judgment. No migration, package publish, or consumer action is part of this mission.
- **Rollback plan:** revert implementation commits `98b2497` through `8522944` and the workflow enforcement commit if regression is discovered before merge. Generated local packages must not be published.
- **Open risks:** independent corrected implementation validation is green; the remaining gate is explicit repo-owner judgment. Coverage margins are intentionally exact rather than inflated; `Messaging.AzureServiceBus` passes at 259/263, so future production line additions require corresponding behavioral tests. This is a maintenance consequence of the mission, not a correctness defect.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets were added. Test connection strings use emulator-only values; local logs may contain Testcontainers-generated emulator connection strings.
- **Data-handling constraints:** no production data, migration, persisted schema, event format, or wire format is involved.
- **Retention expectations:** ASE artifacts remain in repo; command-output logs are local ignored evidence and can be regenerated using the commands above. Local `.nupkg` output is ignored evidence only and must not be published under this mission.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new.
- **Compatibility notes:** `netstandard2.1` compatibility and the project/package reference toggle are preserved; the full package-reference pack pipeline passes. PR validation now requires Docker-backed tests plus coverage measurement to pass on Ubuntu.
- **Recommended sequencing:** review/merge independently after the PR validation result and owner judgment. Future production additions should include tests in the same commit because the gate is exact per assembly.
- **Flags:** none.
