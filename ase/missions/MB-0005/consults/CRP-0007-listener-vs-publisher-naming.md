---
id: CRP-0007
title: Naming — "Listener" vs "Publisher" for the event stream bridge
status: resolved
owner: Devin (agent/session)
target_role: Tim Genge
risk_tier: medium
urgency: blocking
trigger: Human direction post-implementation — public API naming
mission: MB-0005@3
continuity_pack: ase/missions/MB-0005/continuity/CP-MB-0005.md
resolution: RR-0008
created: 2026-12-09
---

# CRP-0007: Naming — "Listener" vs "Publisher" for the event stream bridge

## Decision statement

Human direction: "I'm wondering if 'Listener' is the right term. 'Publisher'? Its the output from the write model into the pub/sub ether that is the event stream topic. Subs could be policies sure, but they could (and more likely) also be View projectors. I don't think listener conveys that relationship." Decide the public name for the feature before merge — cheapest possible moment to rename.

## Minimal context

- **Relevant brief excerpts:** MB-0005 title and throughout use "Event Stream listener"; §7 allowed decisions cover "listener class name, builder extension name" within the approved surface — i.e. naming was delegated to the agent, but the human now wants to revisit it. T-2 boundary: public API additions are approved in shape; a rename pre-merge stays inside the same surface.
- **Constraints:** consistency with existing vocabulary — `PolicyListener` *consumes* from the bus (an `IMessageReceiver` listener); this feature *produces* to the bus. Downstream consumers are policies today but more likely view projectors/read models tomorrow — the name should describe the write-model→bus direction, not a consumer type.
- **Impacted modules:** `WriteModel` (`EventStreamListener` class — internal, `EventStreamListenerBuilder`, `AddEventStreamListener` extension — public), docs (`EventStreamListener.md`, CompositionUsage, README, ai-context), tests, MRP/CP naming.

## Options and trade-offs

### Option A: Rename to "Publisher" (`EventStreamPublisher`, `AddEventStreamPublisher`, `EventStreamPublisherBuilder`)

- **What:** Rename the public surface: `AddEventStreamListener` → `AddEventStreamPublisher`; builder `EventStreamListenerBuilder` → `EventStreamPublisherBuilder`; internal `EventStreamListener` → `EventStreamPublisher`; docs/CRP/MRP updated. The feed abstraction `IEventStreamFeed` likely stays (it names the source, not the direction).
- **Pros:** Accurately describes direction (write model → pub/sub); symmetric with messaging terminology (publisher/subscriber); doesn't imply a specific consumer; future view-projector subscribers unaffected.
- **Cons:** Rework across src + tests + 4 doc surfaces + packs; "Publisher" could be confused with the event *extractor*/schema publishing tool (`CascadeEsdm.EventExtractor`) — different concern (assembly extraction vs runtime bus publishing) but similar word.
- **Risk / cost / timeline:** Low-medium — mechanical rename pre-merge; all tests re-run.
- **Blast radius:** WriteModel public API surface (unreleased); docs.
- **Rollback:** git revert.

### Option B: Keep "Listener" (`AddEventStreamListener` etc.)

- **What:** No rename; ship as committed.
- **Pros:** Zero work; "listener" is already used for `PolicyListener` (though that one genuinely listens/consumes).
- **Cons:** Misleading direction — this component publishes, it does not listen; a future "event stream listener" for inbound feeds would collide conceptually; human has expressed doubt.
- **Risk / cost / timeline:** none now; naming debt persists into first public release where it becomes breaking to change.
- **Blast radius:** none.
- **Rollback:** n/a.

### Option C: Alternative name — e.g. `EventStreamBroadcaster`, `EventStreamRelay`, `EventStreamPublisher` variants

- **What:** Pick a different term if "Publisher" clashes (e.g. with EventExtractor's publish semantics).
- **Pros:** Flexibility.
- **Cons:** "Broadcaster"/"Relay" are less standard than publisher/subscriber; no obvious better fit identified.
- **Risk / cost / timeline:** same as A.
- **Blast radius:** same as A.
- **Rollback:** same as A.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Direction of data flow | estimate | Cosmos event stream → ASB topic; consumers (policies, future view projectors) subscribe — classic pub/sub producer role | `EventStreamListener.cs` |
| Existing vocabulary | estimate | `PolicyListener` consumes via `IMessageReceiver`; `IMessageSender`/`AzureServiceBusSender` already use "send" vocabulary on the bus side | `src/`, `docs/PolicyListener.md` |
| Naming collision check | estimate | `CascadeEsdm.EventExtractor` "publishes" events assemblies at build time — distinct lifecycle (compile-time extraction vs runtime bus bridge) | `src/tools/` |

## Blast radius and rollback

- **What can break:** only internal consistency if rename is partial; public API is unreleased so no consumer breakage.
- **Who is affected:** docs readers; future consumers.
- **Rollback plan:** git revert of rename commit(s).

## Recommendation and question

- **Recommended:** Option A — "Publisher" best matches the pub/sub direction and the human's stated reasoning; rename now while the API is unreleased.
- **Question:** Rename the public surface to `AddEventStreamPublisher`/`EventStreamPublisherBuilder` (+ internal `EventStreamPublisher`) — Option A? Keep "Listener" — Option B? Or prefer a different term — Option C (specify)?

## Follow-up

- **Resolved 2026-12-09:** Tim Genge approved Option A — renamed to `AddEventStreamPublisher`/`EventStreamPublisherBuilder`/`EventStreamPublisher` across src, tests, and docs (`docs/EventStreamPublisher.md`). Resolution record: `ase/missions/MB-0005/resolutions/RR-0008-listener-renamed-publisher.md`.
