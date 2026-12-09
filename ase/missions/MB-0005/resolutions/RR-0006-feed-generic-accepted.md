---
id: RR-0006
title: Keep IEventStreamFeed<TDocument> generic
status: active
risk_tier: medium
triggered_by:
  - CRP-0005
mission: MB-0005@3
decided_by: Tim Genge
approved_by: Tim Genge
decided: 2026-12-09
supersedes: none
superseded_by: none
---

# RR-0006: Keep IEventStreamFeed<TDocument> generic

## 1. Decision outcome [core]

- **Decision:** Keep the shipped `IEventStreamFeed<TDocument> where TDocument : class, IDocument` generic abstraction and `CosmosEventStreamFeed<TDocument>` implementation as committed (`7d2e28d`). No reshape to a non-generic feed.
- **Approved option:** CRP-0005 Option A — human direction "Option A works, I see your reasoning now."
- **Scope of approval:** Covers the feed abstraction shape only. Does not cover CRP-0006 (docs scope) or CRP-0007 (naming) — still open.

## 2. Rationale and trade-offs [core]

- **Why chosen:** The generic is the only option preserving type safety without either a new `Storage.CosmosDb → WriteModel` package edge (Option C, contradicts brief §2/AC-1) or relocating the public `EventDocument` type to abstractions (Option D, breaking API move). Option B's non-generic `IDocument`-yielding feed would force a second deserialisation hop or an unsafe cast in the listener. The generic parameter's flexibility is cheap — it costs one type parameter.
- **Key trade-offs accepted:** Slight API surface noise for a parameter only ever instantiated as `EventDocument` today; a future non-EventDocument feed remains technically possible.
- **Rejected and why:** Option B loses type safety and adds a deserialisation seam; Option C adds a shipped package-graph edge against the brief's stated strategy; Option D relocates a public WriteModel type.

## 3. Constraints and follow-on rules [core]

- MUST: `IEventStreamFeed<TDocument>` stays generic over `IDocument`; implementations must not introduce a `Storage.CosmosDb → WriteModel` (or other infrastructure → WriteModel) package edge to satisfy it.
- SHOULD: if a future mission genuinely needs a non-EventDocument feed, revisit — do not pre-emptively de-genericise.
- **Operational limits:** none.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner / mission approver | medium | 2026-12-09 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0005
- **Evidence relied on:** Human review of CRP-0005 options; layering constraint (`EventDocument` in `CascadeEsdm.WriteModel.EventStream`; Abstractions cannot reference it; AC-1 forbids the Storage.CosmosDb→WriteModel edge); green implementation at commit `7d2e28d` (577/577 tests).
- **Tool outputs:** none — decision on design grounds.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none | — |
| Workflow Runbook (repo, `docs/runbooks/`) | none | — |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0005: resolutions += RR-0006; CRP-0005 marked resolved | applied |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** Human initially directed "does not need to be a generic"; after seeing the layering options in CRP-0005 accepted the generic shape. Recorded here so the reasoning survives for future feed work.
