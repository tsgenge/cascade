---
id: CRP-0006
title: Event stream listener docs must be storage-agnostic
status: resolved
owner: Devin (agent/session)
target_role: Tim Genge
risk_tier: low
urgency: non-blocking
trigger: Human direction post-implementation — documentation tone/scope
mission: MB-0005@3
continuity_pack: ase/missions/MB-0005/continuity/CP-MB-0005.md
resolution: RR-0007
created: 2026-12-09
---

# CRP-0006: Event stream listener docs must be storage-agnostic

## Decision statement

Human direction: "Documentation should be agnostic from Cosmos and not go into implementation detail. As people want to use other storage technology for their EventStreamWriter in future, they can also have different implementations of the IEventStreamFeed. Take a look at the existing tone and content (target audience) of existing documentation." Decide the documentation scope/tone for the new feature and have the docs rewritten accordingly.

## Minimal context

- **Relevant brief excerpts:** MB-0005 §3 AC-9 / MP-cascade-core@3#R-8 — "Changes to shipped public API … must update the relevant docs and `README.md`". The brief does not prescribe docs tone; existing docs (`PolicyListener.md`, `CompositionUsage.md`, `ai-context/cascade-esdm.md`) are consumer-facing and describe abstractions + composition, with provider specifics confined to short provider sections.
- **Constraints:** docs must not foreclose alternative `IEventStreamFeed` implementations (e.g. Table Storage, SQL) — the feature is conceptually "event stream → message bus", Cosmos is today's only feed implementation.
- **Impacted modules:** `docs/EventStreamListener.md` (new), `docs/CompositionUsage.md` (added section), `README.md` (link), `src/tools/CascadeEsdm.AIContext/ai-context/cascade-esdm.md` (added section).

## Options and trade-offs

### Option A: Rewrite docs storage-agnostic (recommended)

- **What:** `EventStreamListener.md` (or renamed per CRP-0007) describes the feature as "publish the event stream to a message bus": `IEventStreamFeed` abstraction, `IMessageSender`, fluent bootstrap, delivery semantics — with Cosmos mentioned only as the current built-in feed provider (like `PolicyListener.md` treats ASB as one transport). Remove/soften Cosmos implementation detail (lease container internals, processor name, instance naming) or move it to a clearly-marked provider note.
- **Pros:** Matches existing docs tone (abstraction-first, provider details minimal); future-proofs for other storage providers; consumers learn the contract, not the Cosmos SDK.
- **Cons:** Rework of 4 doc files; some genuinely useful Cosmos operational detail (lease container auto-creation) must be relocated or dropped.
- **Risk / cost / timeline:** Low — docs only.
- **Blast radius:** docs + ai-context markdown.
- **Rollback:** git revert of doc edits.

### Option B: Keep current docs (Cosmos-specific)

- **What:** Leave docs as written — they document the Cosmos change-feed behaviour in detail.
- **Pros:** Zero work; operational detail preserved.
- **Cons:** Diverges from human direction and existing docs conventions; implies Cosmos is intrinsic to the feature rather than one feed implementation.
- **Risk / cost / timeline:** none now; likely rework later.
- **Blast radius:** none.
- **Rollback:** n/a.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Existing docs tone | estimate | `PolicyListener.md` leads with abstractions/composition; ASB specifics confined to a provider section; `CompositionUsage.md` is provider-agnostic fluent API | `docs/` |
| Current new docs | estimate | `EventStreamListener.md` includes Cosmos lease container/processor details inline | `docs/EventStreamListener.md` |

## Blast radius and rollback

- **What can break:** nothing functional — documentation only.
- **Who is affected:** documentation readers / AI agents consuming `cascade-esdm.md`.
- **Rollback plan:** git revert.

## Recommendation and question

- **Recommended:** Option A — rewrite the four touched doc surfaces to be storage-agnostic, keeping Cosmos as a short "current implementation" note consistent with how `PolicyListener.md` treats Azure Service Bus.
- **Question:** Approve rewriting the docs storage-agnostic (A), or keep the Cosmos-specific detail (B)? If A, should the `leases` container detail be dropped entirely or kept as a one-line provider note?

## Follow-up

- **Resolved 2026-12-09:** Tim Genge approved Option A — docs rewritten storage-agnostic across `docs/EventStreamListener.md`, `docs/CompositionUsage.md`, `README.md`, and `ai-context/cascade-esdm.md`. Cosmos detail condensed to a "Feed Implementations → Cosmos DB" provider section. Resolution record: `ase/missions/MB-0005/resolutions/RR-0007-docs-storage-agnostic.md`.
