---
id: CRP-0005
title: IEventStreamFeed generic vs non-generic (always EventDocument)
status: resolved
owner: Devin (agent/session)
target_role: Tim Genge
risk_tier: medium
urgency: blocking
trigger: Human direction post-implementation — feed abstraction shape reconsideration
mission: MB-0005@3
continuity_pack: ase/missions/MB-0005/continuity/CP-MB-0005.md
resolution: RR-0006
created: 2026-12-09
---

# CRP-0005: IEventStreamFeed generic vs non-generic (always EventDocument)

## Decision statement

Human direction: "The IEventStreamFeed does not need to be a generic. It will always be an EventDocument being pulled from the event stream container. Same for implementation." Decide whether to keep the shipped `IEventStreamFeed<TDocument>` generic or reshape to a non-generic feed — and if non-generic, how to reconcile the `EventDocument`-lives-in-WriteModel layering constraint that motivated the generic in the first place.

## Minimal context

- **Relevant brief excerpts:** MB-0005 §2 strategy — "feed abstraction … yielding `IDocument`s so `Storage.CosmosDb` does NOT reference `WriteModel` (where `EventDocument` lives). Alternative package edge allowed only if justified + C-3." §7 allowed decisions include "feed abstraction name/location (SharedKernel.Abstractions preferred)". AC-1 requires no Storage.CosmosDb → WriteModel edge.
- **Constraints:** `EventDocument` is a public type in `CascadeEsdm.WriteModel.EventStream`; `SharedKernel.Abstractions` sits below WriteModel and cannot see it; `Storage.CosmosDb` must not take a WriteModel dependency without a justified new package-graph edge (brief §2 slow-mode trigger).
- **Impacted modules:** `SharedKernel.Abstractions` (interface), `Storage.CosmosDb` (`CosmosEventStreamFeed<T>`), `WriteModel` (`EventStreamListener`, `EventStreamListenerBuilder`), tests.

## Options and trade-offs

### Option A: Keep `IEventStreamFeed<TDocument>` generic (status quo)

- **What:** Leave implementation as committed — open-generic interface + `CosmosEventStreamFeed<TDocument>`; listener resolves `IEventStreamFeed<EventDocument>`.
- **Pros:** Type-safe; zero rework; all checks green; Storage.CosmosDb stays WriteModel-free; a future non-EventDocument feed remains possible.
- **Cons:** Generic parameter is arguably unused flexibility — only `EventDocument` is ever fed; slight API noise.
- **Risk / cost / timeline:** None — already built and verified.
- **Blast radius:** none.
- **Rollback:** n/a.

### Option B: Non-generic `IEventStreamFeed` in SharedKernel.Abstractions yielding `IDocument`

- **What:** `IEventStreamFeed` with `StartAsync(Func<IReadOnlyList<IDocument>, CancellationToken, Task>)`; `CosmosEventStreamFeed` (non-generic) deserialises change-feed items as `IDocument`-compatible docs; listener casts/filters to `EventDocument`.
- **Pros:** Matches the human's "always EventDocument" intent at the API surface; no generics anywhere; Storage.CosmosDb still WriteModel-free.
- **Cons:** The Cosmos implementation cannot deserialize to `EventDocument` (no WriteModel ref) — it must deserialize to a Cosmos-side document shape and the listener re-materialises `EventDocument`, or the feed yields `JObject`/dictionary and the listener deserialises. Either way a second deserialisation hop or an `IDocument`→`EventDocument` adapter is needed; type safety lost (cast can fail at runtime).
- **Risk / cost / timeline:** Medium — needs a deserialisation strategy for `EventDocument` inside WriteModel (the feed would have to yield raw payloads the listener turns into `EventDocument`, e.g. via the registered `CosmosClient` serializer settings or STJ with `UsingTypeQualifiedName`).
- **Blast radius:** Abstractions API, Cosmos impl, listener, tests.
- **Rollback:** revert to Option A shape.

### Option C: Non-generic `IEventStreamFeed` over `EventDocument`, placed in WriteModel; CosmosDb implements it

- **What:** Move the abstraction next to `EventStreamListener` in `CascadeEsdm.WriteModel`; `CosmosEventStreamFeed` implements it directly.
- **Pros:** Exactly matches the human's intent — feed is definitionally about `EventDocument`; simplest mental model; no casts.
- **Cons:** Requires a new package-graph edge `CascadeEsdm.Storage.CosmosDb` → `CascadeEsdm.WriteModel` (or WriteModel.Abstractions if `EventDocument` moved — it is not there today). This contradicts brief §2's preferred no-new-edge strategy and triggers the slow-mode boundary; every future storage provider would also need the WriteModel edge.
- **Risk / cost / timeline:** Medium-high — dependency-graph change on a shipped package; needs C-3 re-verification and likely brief divergence note (T-4).
- **Blast radius:** Package graph; Storage.CosmosDb nuspec gains WriteModel dependency.
- **Rollback:** revert edge; back to Option A/B.

### Option D: Non-generic feed yielding `EventDocument` with `EventDocument` relocated to SharedKernel.Abstractions

- **What:** Move `EventDocument` (and its `EventEnvelope` dependency — already in Contracts) down to abstractions; feed + impl + listener all non-generic.
- **Pros:** Clean non-generic design with full type safety; no new package edge (Abstractions already sees Contracts).
- **Cons:** Relocates a shipped public type (`CascadeEsdm.WriteModel.EventStream.EventDocument`) — namespace/API break for any consumer; `EventDocument` is arguably WriteModel domain (it is the write-side stream document), so moving it down may be architecturally wrong.
- **Risk / cost / timeline:** Medium — public API relocation; binary/source breaking for consumers of the type.
- **Blast radius:** WriteModel public surface; all `EventDocument` references.
- **Rollback:** type-forward or revert before first publish.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Current implementation | test | Generic feed compiles, 577 tests green incl. AC-7 functional | commit `7d2e28d` |
| Layering constraint | estimate | `EventDocument` in `CascadeEsdm.WriteModel.EventStream`; Abstractions cannot reference it; Storage.CosmosDb→WriteModel edge is the avoided outcome per brief §2/AC-1 | brief, csproj graph |
| Deserialisation path | estimate | Cosmos change feed deserialises via client serializer to whatever `T` the processor is built with; `EventDocument` only resolvable where WriteModel is referenced | `CosmosEventStreamFeed.cs` |

## Blast radius and rollback

- **What can break:** Option B adds a deserialisation seam; Option C adds a shipped package edge; Option D moves a public type.
- **Who is affected:** Package consumers of Abstractions/Storage.CosmosDb/WriteModel.
- **Rollback plan:** All options revert to the committed generic shape; nothing is published yet.

## Recommendation and question

- **Recommended:** Option A (keep generic) unless the human prefers Option B — the generic costs little and is the only option preserving type safety without a package edge or a public-type relocation. If "always EventDocument" is a hard requirement, Option B is the least-bad reshape.
- **Question:** Keep `IEventStreamFeed<TDocument>` generic (A), reshape to non-generic `IDocument`-yielding feed (B), accept a Storage.CosmosDb→WriteModel edge for a non-generic `EventDocument` feed (C), or relocate `EventDocument` to abstractions (D)?

## Follow-up

- **Resolved 2026-12-09:** Tim Genge approved Option A ("Option A works, I see your reasoning now"). Resolution record: `ase/missions/MB-0005/resolutions/RR-0006-feed-generic-accepted.md`. `IEventStreamFeed<TDocument>` and `CosmosEventStreamFeed<TDocument>` remain as committed in `7d2e28d`; no code change required.
