---
id: RR-0009
title: Accept MRP-0005 — event stream publisher (Cosmos change feed to Service Bus topic)
status: active
risk_tier: medium
triggered_by:
  - MRP-0005
mission: MB-0005@3
decided_by: Tim Genge (repo owner)
approved_by: Tim Genge (repo owner)
decided: 2026-12-09
supersedes: none
superseded_by: none
---

# RR-0009: Accept MRP-0005 — event stream publisher (Cosmos change feed to Service Bus topic)

## 1. Decision outcome [core]

- **Decision:** Accept the MB-0005 delivery — `IEventStreamFeed<TDocument>` feed abstraction, `CosmosEventStreamFeed<TDocument>` change-feed implementation, and `EventStreamPublisher` hosted service + `AddEventStreamPublisher` fluent bootstrap publishing `EventEnvelope`s to a message bus topic.
- **Approved option:** accept (merge-ready)
- **Scope of approval:** Covers merging PR #42 (`mb-0005-event-stream-listener` → `develop`) as delivered, including the post-implementation consult resolutions RR-0006 (generic feed kept), RR-0007 (storage-agnostic docs), RR-0008 (Listener→Publisher rename). Does NOT cover package publishing, version bumps of shipped packages, or additional `IEventStreamFeed` implementations for other storage providers.

## 2. Rationale and trade-offs [core]

- **Why chosen:** All 9 ACs verified — feed abstraction with no Storage.CosmosDb→WriteModel edge, Cosmos change-feed implementation, fluent bootstrap with PolicyListener-style validation, at-least-once delivery, dedicated EventId logging, and an end-to-end functional test (Cosmos insert → ASB receive asserting topic/body/session id). 577 tests green, `build-local.ps1` green end-to-end.
- **Key trade-offs accepted:** at-least-once delivery requires downstream consumers to tolerate duplicates; the `leases` container is auto-created in consumer Cosmos databases on first publisher start; public API names settled as "publisher" (direction: write model → bus).
- **Rejected and why:** non-generic feed (CRP-0005 Option A kept generic — preserves type safety without a package edge); Cosmos-specific docs (CRP-0006 — docs are abstraction-first with Cosmos as provider note); "Listener" naming (CRP-0007 — misdescribed direction).

## 3. Constraints and follow-on rules [core]

- MUST: keep `IEventStreamFeed<TDocument>` generic over `IDocument`; infrastructure implementations must not gain a WriteModel reference to satisfy it (RR-0006).
- MUST: keep event-stream-publisher docs storage-agnostic; new `IEventStreamFeed` implementations get a short provider section (RR-0007).
- MUST: use "publisher" vocabulary for this feature; `PolicyListener` keeps "listener" (RR-0008).
- SHOULD: future storage providers implement `IEventStreamFeed<TDocument>` and register it alongside their storage builder.
- **Operational limits:** none new.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner — merge-readiness reviewer | medium | 2026-12-09 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** MRP-0005 (`ase/missions/MB-0005/merge-readiness/MRP-0005-event-stream-listener.md`)
- **Resolutions applied during review:** RR-0006, RR-0007, RR-0008 (CRP-0005/6/7)
- **Evidence relied on:** MRP-0005 scope-to-proof map and verification bundle — C-1 build 0 errors, C-2 577/577 tests, C-3/C-4 `build-local.ps1` green (9 nupkgs); AC-7 functional test green.
- **Tool outputs:** PR https://github.com/tsgenge/cascade/pull/42

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — no reusable lesson beyond existing rules; the CRP-resolution STOP and `pending_execution` conventions were captured as skill updates (commit `1ac7f81`, `8a4c297`) outside this RR's scope | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — C-1..C-4 performed as designed | none |
| Workflow Runbook (mission delta) | none — no mission runbook exists | none |
| Mission Brief (active / template) | MB-0005: `status` → `done`, section 8 merge row | applied |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** Closes MB-0005 review. On merge, mission pack MP-MB-0005 → `status: closed`, CP-MB-0005 → `status: closed`, and this record links from the MRP.
