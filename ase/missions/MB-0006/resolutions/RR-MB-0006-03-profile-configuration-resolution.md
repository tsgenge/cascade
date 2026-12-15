---
id: RR-MB-0006-03
title: Require discoverable view-profile configurations in UsingProjection
status: active
risk_tier: medium
triggered_by:
  - CRP-MB-0006-03
mission: MB-0006@3
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-14
supersedes: none
superseded_by: none
---

# RR-MB-0006-03: Require discoverable view-profile configurations in UsingProjection

## 1. Decision outcome [core]

- **Decision:** “Option A, though note a View must have a configuration defined in the same assembly. If it cannot be resolved, collate and throw an collated exception listing all views added with AddView that did not have a configuration defined. without configuration, the view would be invalid. Not throwing an exception during bootstrapping leaves it open to late failure in production.”
- **Approved option:** CRP-MB-0006-03 Option A, modified to make same-assembly profile configuration mandatory and fail fast during bootstrapping when any added view lacks one.
- **Scope of approval:** confirm and retain the dependency-resolution direction already applied in commit `202c3db69f4c3346bd521c93c6871c10a4eaa88e`, refine it so every view added through `UsingProjection`/`AddView` has at least one discoverable concrete `ViewProfileConfiguration<TView>` in the view's own assembly, keep the configuration contract internal, and validate the corrected composition path. This covers the `IViewEventRegister<>` lifetime correction needed for registered projection events to be visible to the singleton AutoMapper profile/projector pipeline. It does not authorize decorator redesign, replay implementation, distributed-locking implementation, telemetry redesign, public registration-contract expansion, or unrelated production changes.

## 2. Rationale and trade-offs [core]

- **Why chosen:** auto-discovery matches the documented framework-owned configuration model without exposing the internal configuration interface or requiring repetitive manual DI registrations. Mandatory same-assembly configuration makes invalid projection composition fail during bootstrapping rather than later in production.
- **Key trade-offs accepted:** composition performs assembly scanning for configuration types; a view without a concrete configuration in the same assembly is invalid even if it could technically start with an empty mapping profile; commit `202c3db` is treated as partially retrospective decision work that must be validated and refined rather than assumed approved.
- **Rejected and why:** Option B was rejected because it expands/reshapes public registration surface and pushes repetitive DI knowledge onto consumers; Option C was rejected because it would leave documented view mapping nonfunctional and permit late production failure.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Discover concrete, non-abstract `ViewProfileConfiguration<TView>` implementations for each configured view from that view's own assembly and register them through the internal closed `IViewProfileConfiguration<TView>` contract.
  - Require at least one discoverable configuration for every view added through `AddView`, including views added indirectly through assembly scanning.
  - Collate all missing-configuration views and throw one bootstrapping exception whose message lists every offending view and states the same-assembly configuration requirement; do not throw only for the first missing view and do not defer this failure to first projection use.
  - Keep `IViewProfileConfiguration<TView>` internal; do not make it public or require consumers to register that interface manually.
  - Keep the `RootViewProfile<TView>` dependency empty-resolvable in shape (for example `IEnumerable<>` rather than a required array) while ensuring mandatory configuration validation occurs before successful composition.
  - Preserve the singleton `IViewEventRegister<>` correction unless implementation evidence proves a different lifetime is required for the same approved behavior.
  - Add regression coverage for discovered configuration use, missing single/multiple configuration failure with a collated message, same-assembly enforcement, and scoped resolution of the decorated closed projector pipeline.
  - Update canonical docs and AI-context text so the same-assembly requirement and fail-fast validation are explicit.
  - Re-run required validation and refresh MB-0006 merge-readiness evidence.
- SHOULD:
  - Make configuration discovery ordering deterministic where ordering can affect AutoMapper profile construction.
  - Keep the implementation localized to read-model composition/configuration, tests, docs/AI-context, and ASE artifacts.
- **Operational limits:** this decision is limited to MB-0006 and PR #44. Any additional pre-existing defect outside this exact configuration/composition correction path requires a new consult unless it is a routine correction necessary to prove this approved behavior.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; selected Option A with mandatory same-assembly configuration and fail-fast collation in direct CRP answer | medium | 2026-12-14T21:25 |
| Tim Genge | Repo owner review of this record before activation; direct answer “Approve and implement” | medium | 2026-12-14T21:30 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-MB-0006-03.
- **Evidence relied on:** CRP-MB-0006-03 evidence bundle: targeted repro, source inspection of the internal configuration contract, documentation inspection, and Devin Review state.
- **Tool outputs:** `/tmp/mb6-profile-repro.log`; `/tmp/mb6-post202c-targeted-tests.log`; PR #44 checks at commit `202c3db` showing Build and Test, Devin Review, and codecov/patch green.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific composition correction, not a reusable rule | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | none |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | none |
| Mission Brief (active / template) | active MB-0006 should be updated to version 3 to include RR-MB-0006-03 in the bounded production-change exception and record the mandatory same-assembly view-configuration constraint | proposed |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** created from the repo owner’s direct answer to CRP-MB-0006-03. Commit `202c3db` pre-existed this record through the PR review auto-fix path and is treated as unapproved retrospective work until this record is activated. Activated and execution authorized by the repo owner’s direct answer “Approve and implement” on 2026-12-14T21:30. The mission brief was reconciled to version 3 as part of activation.
