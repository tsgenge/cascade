---
id: MRP-0001
title: Extract event/command contracts to CascadeEsdm.Contracts
mission: MB-0001@3
runbook: WR-cascade-dotnet@2
mission_runbook: none
mentorship: MP-MB-0001@2
mentorship_packs:
  - MP-cascade-core@2
resolutions:
  - RR-0001
readiness: merge-ready
pr: https://github.com/tsgenge/cascade/pull/35
risk_tier: high
created: 2026-12-08
review_outcome: pending
---

# MRP-0001: Extract event/command contracts to CascadeEsdm.Contracts

## Summary [core]

Merge-ready. All 8 acceptance properties pass with green build/test/pack evidence (518 tests, 0 failures). One post-brief decision captured via CRP-0001/RR-0001 (transitive Contracts references — now MP-cascade-core@2#R-9). Open items for reviewer: approved namespace breaking change for moved types; serialization audit found no persisted/wire format impact.

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1 | `dotnet build` Contracts both TFMs; csproj inspection | 0 ProjectReferences; BCL + System.Text.Json only | pass |
| AC-2 | File/type inventory; namespace grep | 19 files under `src/contracts/CascadeEsdm.Contracts/{Commands,Events,Security,ValueObjects,Extensions,Serialisation}`; all `CascadeEsdm.Contracts.*` | pass |
| AC-3 | Public surface inspection | `CreateEvent` → `CommandEnvelopeExtensions` (WriteModel.Abstractions); `ForAggregate`/`ToSubject` → `AggregateRootExtensions` (SharedKernel.Abstractions); Contracts has no `IAggregateRoot` dependency | pass |
| AC-4 | `dotnet build` + `dotnet test` solution-wide | Build 0 errors; tests 518/518 (Contracts.UnitTests 104, SharedKernel.UnitTests 13, ReadModel.Tests 59, EventExtractor.Tests 100, WriteModel.Tests 242 incl. Docker functional) | pass |
| AC-5 | Moved serialisation tests + round-trip | SerialisationTypeNameResolver/SchemaTypeNameMapper/TypeEncoding tests moved and green; EventEnvelopeTests round-trip added | pass |
| AC-6 | New test project in slnx with moved + new tests | `tests/CascadeEsdm.Contracts.UnitTests` — 104 tests, all pass | pass |
| AC-7 | Pipeline files + `./build-local.ps1` | Contracts first in `build-local.ps1`, `publish-packages.yml`, `QUICK_START.md`; full pipeline green both `UseProjectReferences` modes | pass |
| AC-8 | Docs review | New `docs/Contracts.md`; README package table + further-reading; `docs/Commands.md`, `Events.md`, `Policies.md`, `EventExtractor.md`, `MP-cascade-core.md`, `cascade-esdm.md` updated; grep clean of stale namespaces | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release` (via slnx) | 0 errors, both TFMs | terminal / CI |
| C-2 | `dotnet test` | 518 passed, 0 failed | terminal / CI |
| C-3 | `./build-local.ps1 -SkipTests` (package-refs mode) | All 9 packages packed; nuspec graph verified — Contracts leaf, declared only by SharedKernel.Abstractions (RR-0001/R-9) | `artifacts/*.nupkg` |
| C-4 | `./build-local.ps1` (full, incl. tests) | Green | terminal |

- **New tests added:** `EventEnvelopeTests` (constructors, `CreateEvent` extension flows, JSON round-trip) in `tests/CascadeEsdm.Contracts.UnitTests`.
- **Edge and failure cases covered:** serialisation type-name resolution/encoding, value-object parsing/validation, claim/identity construction — all via moved tests plus new envelope coverage.
- **Property-style checks:** none beyond existing suite conventions.
- **Relevant logs:** functional tests ran against Testcontainers (CosmosDb emulator, SQL Server, Service Bus emulator) via Rancher Desktop — 242/242 in WriteModel.Tests.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** compiler warnings only; pre-existing warnings unchanged in kind (nullable annotations in moved serialisation converters carried over verbatim per "no behavior changes" constraint).
- **Complexity signals:** file moves were `git mv` renames; namespace/usings updates mechanical; no logic changes inside moved types.
- **Change coherence:** 186 files in main commit — ~135 using-only updates, 19 moves, csproj/slnx/pipeline/docs/test-project changes; all inside declared touch set.
- **Style adherence:** file-scoped namespaces, record shapes and `[JsonConstructor]`s preserved identically.

## 4. Rationale and trade-offs [core]

- **What was done:** Extracted contracts into dependency-free `CascadeEsdm.Contracts`; decoupled aggregate helpers into extension methods; updated graph, tests, pipelines, docs.
- **Why this approach:** bottom-up move (value objects → security → events → commands → serialisation) kept each step compilable; extension-method split was the only way to keep Contracts free of `IAggregateRoot` without changing call sites.
- **Alternatives considered and why rejected:** keeping contracts in SharedKernel.Abstractions (rejected — violates the mission goal of a standalone transmission contract); type-forwarding shims for old namespaces (rejected — approved breaking change, adds permanent surface); explicit Contracts references downstream (rejected — RR-0001, transitive flow is the convention).

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Dependency closure mapped | Yes | `Metrics` (ProjectionOutcome) left in SharedKernel.Infrastructure.Serialisation — only consumer is ReadModel's ProjectorTelemetryDecorator, not in move list | within envelope (agent decision, CP) |
| 2. Contracts compiles standalone both TFMs, no project refs | Yes | — | — |
| 3. All projects/tests compile; `dotnet test` green | Yes | — | — |
| 4. Serialization round-trip + type-name resolution verified | Yes | Audit found framework types are never `$type`-discriminated; `EventSource.Value`/`Subject.Value` embed consumer type+assembly names (unchanged) → no persisted/wire format impact, no T-1 consult needed | CP evidence |
| 5. `build-local.ps1` pack order + full pipeline green | Yes | — | — |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Explicit Contracts refs in Abstractions csprojs | Reverted | Build+pack green either way; convention is transitive flow | CRP-0001 / RR-0001 |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: dotnet test Cascade.Esdm.slnx — 518/518 passed (2026-12-08)
    access: internal
  - id: E-2
    type: log
    pointer: ./build-local.ps1 package-refs mode — 9 nupkgs, nuspec deps verified
    access: internal
  - id: E-3
    type: log
    pointer: git commits 3349fe8 (implementation), dda8764 (dep graph), bf82129/57f00ac/672fdfe (governance)
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0001@3
- **Workflow Runbook:** WR-cascade-dotnet@2
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0001@2, derived from MP-cascade-core@2
- **Resolution Records:** RR-0001 (transitive Contracts dependency — active)
- **Consultation Request Packs raised:** CRP-0001 (retrospective, resolved)
- **Key tool outputs / logs / traces:** `dotnet test` summary; `build-local.ps1` output; nuspec dependency listings; Continuity Pack `ase/missions/MB-0001/continuity/CP-MB-0001.md`

## 9. Risk and rollout plan [core]

- **Blast radius:** all packages consuming moved types see namespace changes (`CascadeEsdm.SharedKernel.*`/`CascadeEsdm.WriteModel` → `CascadeEsdm.Contracts.*`) — approved breaking change; consumers must update usings and add the Contracts package (flows transitively via SharedKernel.Abstractions).
- **Backward compatibility:** namespaces intentionally broken; serialized formats unchanged (audit in CP checkpoint 4); `ISecurityDescriptor` and aggregate machinery unchanged.
- **Rollout steps:** merge to develop → normal release pipeline publishes Contracts first (pack order already updated).
- **Rollback plan:** revert merge; no persisted data migration needed since formats are unchanged.
- **Open risks:** consumers with persisted payloads naming moved *framework* types would break — audit found none exist in practice; new consumers should reference `CascadeEsdm.Contracts` directly for transmission-only scenarios.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** n/a — no secrets; local-feed artifacts gitignored.
- **Data-handling constraints:** none.
- **Retention expectations:** mission artifacts retained under `ase/missions/MB-0001/` per ASE process.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new — Contracts depends only on BCL + System.Text.Json.
- **Compatibility notes:** `netstandard2.1` + `net10.0` targets preserved (MP-cascade-core@2#R-3).
- **Recommended sequencing:** land before any consumer adopts Contracts-only transmission; EventExtractor-generated projects already emit the new references.
- **Flags:** none.
