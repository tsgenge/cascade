---
id: RR-0007
title: Event stream listener docs rewritten storage-agnostic
status: active
risk_tier: low
triggered_by:
  - CRP-0006
mission: MB-0005@3
decided_by: Tim Genge
approved_by: Tim Genge
decided: 2026-12-09
supersedes: none
superseded_by: none
---

# RR-0007: Event stream listener docs rewritten storage-agnostic

## 1. Decision outcome [core]

- **Decision:** Rewrite all documentation surfaces for the event stream listener feature to be storage-agnostic, matching the existing docs tone (abstraction-first, provider specifics confined to a provider section). Cosmos DB remains documented only as the current `IEventStreamFeed` implementation.
- **Approved option:** CRP-0006 Option A — human direction "Documentation should be agnostic from Cosmos and not go into implementation detail… they can also have different implementations of the IEventStreamFeed."
- **Scope of approval:** Covers the four touched doc surfaces: `docs/EventStreamListener.md` (rewritten), `docs/CompositionUsage.md`, `README.md`, `src/tools/CascadeEsdm.AIContext/ai-context/cascade-esdm.md`. Does not cover CRP-0007 (naming) — still open; if a rename is approved the docs will need a mechanical follow-up rename.

## 2. Rationale and trade-offs [core]

- **Why chosen:** The feature is conceptually "event stream → message bus"; `IEventStreamFeed` is the extension point and future storage providers (Table Storage, SQL, etc.) can supply their own implementations. Cosmos is today's only feed implementation, not an intrinsic part of the feature.
- **Key trade-offs accepted:** Cosmos operational detail (lease container, change-feed processor) condensed to a short "Feed Implementations → Cosmos DB" provider section rather than dropped entirely.
- **Rejected and why:** Option B (keep Cosmos-specific docs) diverges from human direction and existing docs conventions.

## 3. Constraints and follow-on rules [core]

- MUST: docs describe the feature via `IEventStreamFeed`/`IMessageSender` abstractions; provider names appear only as examples ("e.g. `UsingCosmosDbStorage`") or in the provider section.
- SHOULD: any future `IEventStreamFeed` implementation gets a short subsection under "Feed Implementations".
- **Operational limits:** none.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner / mission approver | low | 2026-12-09 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0006
- **Evidence relied on:** Human direction on docs tone/scope; existing docs conventions (`PolicyListener.md` abstraction-first with provider section at end; `CompositionUsage.md` provider-agnostic).
- **Tool outputs:** rewritten files listed in §1.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none | — |
| Workflow Runbook (repo, `docs/runbooks/`) | none | — |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0005: resolutions += RR-0007; CRP-0006 marked resolved | applied |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** If CRP-0007 approves a rename (Listener→Publisher), doc surfaces will need a mechanical rename pass; the agnostic structure carries over unchanged.
