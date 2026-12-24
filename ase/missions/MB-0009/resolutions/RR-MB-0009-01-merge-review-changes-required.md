---
id: RR-MB-0009-01
title: Record MB-0009 merge review changes required
status: active
risk_tier: medium
triggered_by:
  - MRP-MB-0009
mission: MB-0009@2
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-24
supersedes: none
superseded_by: none
---

# RR-MB-0009-01: Record MB-0009 merge review changes required

## 1. Decision outcome [core]

- **Decision:** MRP-MB-0009 receives the challenging-model review judgment `changes required` for PR head `ad3a221a42b10762e4e01dc4c2803c05a9f9d5b2`.
- **Approved option:** `changes required`.
- **Scope of approval:** correct the two acceptance findings within the approved mission envelope, reconcile the delivery-governance evidence, refresh validation, and resubmit the MRP. The scope covers stale-resistant local coverage measurement, meaningful Application Insights and Service Bus behavior assertions, correction of minor evidence inaccuracies, and recording of the challenge analysis/dispositions. It does not approve production behavior changes, public API changes, coverage exclusions, target weakening, dependency expansion, or new test projects.

## 2. Rationale and trade-offs [core]

- **Why chosen:** the independent review reproduced green CI and accurate fresh-root coverage numbers, so rejection is unnecessary, but it also demonstrated that a reused local coverage root can pass through stale reports and that several tests assert invocation or object resolution rather than the behavior named by the test.
- **Key trade-offs accepted:** the measurement harness now requires explicit run preparation and freshness evidence, making direct reuse of a coverage directory invalid by design. Telemetry tests must use the OpenTelemetry-based capture pipeline exposed by Microsoft.ApplicationInsights 3.2.0 because the classic `ITelemetryChannel` extensibility point is not present in that version.
- **Rejected and why:** accepting the MRP unchanged would leave AC-3 and AC-4 evidence weaker than their written properties; rejecting the mission is disproportionate because the findings are correctable through test and harness changes already inside MB-0009.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Require every local and CI production-coverage measurement to use a coverage root prepared as empty or unique before the test run.
  - Fail the production coverage gate when the run manifest is absent, malformed, or a Cobertura report predates the prepared run.
  - Retain positive, absent-assembly, below-threshold, missing-manifest, and stale-report gate evidence.
  - Assert emitted Application Insights metric, event, exception, and on-dispose operation telemetry rather than merely asserting that invocation does not throw.
  - Verify the configured Service Bus client/session options directly, or rename and justify narrower tests.
  - Reconcile CP `pending_execution`, correct stale evidence counts and whitespace hygiene, and preserve this review round in MRP history before owner acceptance.
- MUST NOT:
  - Weaken the exact per-assembly 95% comparison, treat absent assemblies as passing, add coverage exclusions, or use stale reports to inflate coverage.
  - Change production behavior, public APIs, package dependencies, namespaces, persisted formats, wire formats, or security behavior.
  - Mark AC-3 or AC-4 passing without regenerated evidence from the corrected harness and tests.
- SHOULD:
  - Keep the harness repo-owned and use the same gate implementation locally and in PR validation.
  - Prefer direct OpenTelemetry exporter capture plus a non-network Azure Monitor transport over reflection into Microsoft.ApplicationInsights internals.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; supplied the challenging-model judgment "Review judgment: changes required" and directed "Update MB-009 based on this feedback" | medium | 2026-12-24T17:05Z |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** MRP-MB-0009; reviewed implementation commit `8522944c4e4cb843d64d9b87ca643c4d724fb0e6`, artifact/PR head `ad3a221a42b10762e4e01dc4c2803c05a9f9d5b2`.
- **Review findings:** reusable local coverage root permits stale hits; several Application Insights and Service Bus tests assert invocation/resolution instead of named behavior; challenge and delivery-governance metadata is incomplete; minor whitespace and PR evidence is stale.
- **Evidence relied on:** reviewer-reproduced fresh-root 1037/1037 test pass, fresh-root all-assembly gate pass, downloaded artifact-head coverage gate pass, absent/below-threshold controls, focused telemetry/Service Bus tests, green GitHub run `51484427716`, and the reviewer's stale-root reproduction.
- **Execution direction:** direct owner instruction to update MB-009 based on the challenging-model feedback.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — the existing test-convention and no-vacuous-test rules already cover the correction | applied (no change) |
| Workflow Runbook (repo, `docs/runbooks/`) | none — this mission corrects evidence within existing checks; reusable challenge-process changes need separate owner direction | applied (no change) |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | applied (no change) |
| Mission Brief (active / template) | MB-0009 records challenge metadata and status history without changing scope or acceptance properties | applied (MB-0009@2) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** this record captures the first MB-0009 review judgment. Rework and regenerated evidence are recorded in CP-MB-0009 and the refreshed MRP before resubmission.
