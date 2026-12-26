# View Projection Event Stream Replay

Status: discussion proposal — not implemented  
Date: 2026-12-26

## Purpose

This document explores how Cascade could repair a view projection when the projector detects that an aggregate event stream is out of sequence for that view. Detection already exists: `ViewProjector<TView>` returns `ProjectionOutcome.Replay` when the incoming event sequence is greater than the stored checkpoint plus one. The missing piece is deciding what replay means, who orchestrates it, and how the design behaves when multiple projection instances, transports, and storage failures are involved.

The scope here is **gap repair for an existing projection**: the event stream is the source of truth, one or more events were not projected for a view, and the view must catch up without changing event history. Rebuilding a view after projection logic changes, restoring a corrupted view container, or migrating persisted projection formats are related operations but are not the primary scenario.

## Current implementation facts

These are the constraints observed in the current code:

- `ViewProjector<TView>` stores one sequence checkpoint per view type and aggregate `Subject` through `IViewSequenceStore<TView>`.
- A lower sequence returns `Stale`; a sequence more than one ahead returns `Replay`; otherwise projection proceeds and the checkpoint is saved.
- `ProjectorReplayDecorator<TView>` logs that the view requires replay but does not orchestrate one.
- `ProjectionResult<TView>.ToMessage()` currently says `Replay requested, but don't know how.`
- `ProjectionListener` dead-letters a message whose outcome is `Replay`.
- The existing `EventStreamReader` is internal to the write model, reads all events for a typed aggregate, and does not request sequence ordering in its storage query.
- The event stream publisher normally sets the Service Bus session id to `envelope.Subject.Value`; session-aware projection subscriptions can therefore reduce per-subject reordering, but sessions are a transport configuration rather than a complete replay mechanism.
- `ProjectorConcurrencyDecorator<TView>` only takes a distributed lock for views evaluated as multi-aggregate views. Single-aggregate projection currently has no distributed mutual exclusion outside any transport session ordering.
- `IDistributedLockProvider` exposes only asynchronous acquire/dispose operations. It has no timeout, try-acquire result, cancellation token, or fencing token.
- `MessageAction.Schedule` exists in the shared messaging enum, but the Azure Service Bus receivers currently support only complete, abandon, and dead-letter actions.
- Projection row writes and sequence-checkpoint writes are separate storage operations. They are not atomic.
- The sequence store uses Azure Table storage through `ITableStore<TEntity>`, while view rows use view persistence such as Cosmos DB or SQL Server. There is no cross-store transaction covering both.
- Sequence rows are partitioned by the lowercase simple view type name. Two view types with colliding simple names would also collide in replay/checkpoint identity unless composition forbids them.

Two details deserve attention before replay is implemented:

1. `ViewProjector<TView>` treats `@event.Sequence < lastSequence.Value` as stale. A redelivery of the checkpointed event, where the values are equal, is not stale under that test and may be projected again.
2. Because hydration/replay ordering is only as strong as the reader, replay should not use the existing unordered `ReadAllAsync` shape without adding ordering and range validation.

## Important distinctions

### Transport/pipeline gap versus event-stream gap

A **transport/pipeline gap** means the event store contains a contiguous sequence, but publication, delivery, dead-lettering, or projection prevented one or more events from being applied to the view. This is the happy-path replay scenario.

An **event-stream gap** means the event store itself lacks a sequence number. That violates the write-side stream invariant. Replay must not silently skip it because doing so would permanently hide write corruption. This path requires parking the replay and operator intervention.

### Missed event versus non-applicable event

A view checkpoint advances even when an event is `NotApplicable` to the view. Therefore a view can have no row mutation for a sequence while still being correct. Replay must replay envelopes through the normal projection rules rather than assuming every sequence mutates a row.

### Gap repair versus full rebuild

Gap repair starts at the first unprojected sequence and relies on the invariant that no later sequence in that subject has already been checkpointed for the view. Full rebuild discards or reconstructs affected rows from a known point. Full rebuild is the safer answer when projection logic changed, sequence checkpoints are untrustworthy, row state is entangled across multiple streams, or non-idempotent partial writes cannot be ruled out.

## Correctness requirements

A replay design should preserve these properties:

1. **No silent reordering:** events for one view and subject are projected in ascending sequence order.
2. **No silent sequence skipping:** a missing sequence in the event store is a write-side corruption signal, not a replayable gap.
3. **Single repair owner:** only one worker may repair a given `(view, subject)` at a time.
4. **Racing normal projection is controlled:** normal delivery and replay cannot concurrently mutate the same checkpoint.
5. **Progress is resumable:** a crashed replay can resume from the durable sequence checkpoint without requiring the original broker message.
6. **Replay is bounded:** a hot aggregate cannot turn one repair into an endless catch-up loop without progress accounting.
7. **Failures are visible:** deterministic projection failures and event-store holes become parked/dead-lettered operational items with enough metadata to repair them.
8. **Replay remains transport-neutral:** Service Bus sessions, locks, and retry behavior may improve delivery, but the core recovery algorithm must not depend on one broker.
9. **No recursive publication:** replay should read the event stream directly rather than republishing historical events to the domain topic, where every view subscription would receive them again.
10. **Projection side effects are explicit:** notifications, external lookups, and custom mapping side effects need defined replay behavior.

## Candidate architectures

| Option | Happy path | Main advantage | Main weakness |
|---|---|---|---|
| A. Inline catch-up in the projection handler | On `Replay`, read missing events and project them before settling the triggering message | Low latency; few moving parts | Long repairs hold broker/message locks; crashes are harder to observe; hot streams can exceed processing time |
| B. Durable replay request plus background worker | Persist/merge a `(view, subject)` repair request, complete or defer the triggering message, and let a worker catch the stream up | Resumable, observable, deduplicated, distributed-system friendly | More storage/state-machine complexity; view lags while repair is pending |
| C. Republish missing events to the projection topic | Read the event stream and send historical envelopes back through the normal listener | Reuses existing listener path | Causes cross-view fanout, ordering complications, duplicate notifications, and recursive replay risk |
| D. Manual dead-letter replay | Keep current dead-letter behavior and have operators redrive or rebuild | No framework complexity | Operationally fragile; redriving after store-based repair can duplicate effects; not a distributed-system solution |
| E. Full view or row rebuild | Delete/reconstruct affected rows and replay from stream start or a snapshot | Strongest correction when state is untrusted | Expensive and destructive; requires ownership/rebuild semantics that do not exist today |

Recommendation: design around **B, with A as an optional fast path**. Both should use the same replay coordinator, ordered event-range reader, checkpoint validation, and failure policy. Small gaps may complete inline; large gaps, lock contention, or repeated failure should fall back to the durable control-plane flow. C should be rejected for routine repair. E should remain a separate recovery mode rather than the default response to a sequence gap.

## Proposed target model

### Replay request identity and metadata

The unit of repair should be `(view type, subject)`. A request should carry at least:

- view type name
- subject value and aggregate type/id components
- checkpoint observed at detection
- first missing sequence
- highest triggering sequence observed
- detection time and last update time
- attempt count and lifecycle state
- last error category/message
- worker/lease identity where applicable

`ProjectionResult<TView>` currently carries only `ReplayTime` for a replay outcome. If the listener or coordinator is expected to act without re-reading the projector internals, the result or an adjacent replay-request object needs sequence and subject metadata.

Possible states:

```text
Pending → Leased/Replaying → Completed
       → RetryScheduled    → Completed
       → Parked            → operator action
```

Requests for the same `(view, subject)` should merge monotonically: the highest observed target sequence increases, while the first missing sequence is derived from the current durable checkpoint rather than being blindly overwritten.

### Happy path: synchronous fast path

```mermaid
sequenceDiagram
    participant SB as Projection subscription
    participant L as ProjectionListener
    participant P as ViewProjector
    participant C as ReplayCoordinator
    participant ES as Event stream store
    participant VS as View/sequence stores

    SB->>L: Event sequence N
    L->>P: Project envelope
    P->>VS: Read checkpoint C
    P-->>L: Replay when N > C + 1
    L->>C: Repair(view, subject, C+1..N)
    C->>C: Acquire view+subject lease
    C->>VS: Re-read checkpoint
    C->>ES: Read ordered sequence range C+1..N
    ES-->>C: Contiguous envelopes
    loop ascending sequence
        C->>P: Project envelope through normal rules
        P->>VS: Mutate rows and advance checkpoint
    end
    C-->>L: Replay completed
    L->>SB: Complete triggering message
```

Fast-path rules:

1. Acquire the same mutual-exclusion scope used by normal projection for `(view, subject)`. If the projector does not currently lock single-aggregate views, replay introduces a coordination hole that must be closed first.
2. Re-read the checkpoint after acquiring the lease. Another instance may already have repaired the stream.
3. Read only the bounded range through the triggering sequence. Do not chase newly appended events indefinitely; queued or future messages can handle those.
4. Validate that every sequence in the range exists exactly once and belongs to the expected subject.
5. Invoke the normal projection mapping rules in ascending order. `NotApplicable` and `RecordNotFound` still advance the checkpoint exactly as they do today.
6. Complete the triggering broker message only after the bounded repair succeeds.
7. Emit telemetry with view, subject, checkpoint range, event count, duration, attempt, and outcome.

The coordinator cannot naively call the fully decorated `IViewProjector<TView>` from inside the same pipeline: doing so can recursively enter replay handling, reacquire a non-reentrant lock, and emit duplicate notifications. Composition needs an explicit replay-mode pipeline or access to the inner projector while retaining the desired telemetry and notification policy.

The fast path is attractive when the gap is small, perhaps one to a configurable maximum number of events. The threshold should be operations/configurable rather than hard-coded universally.

### Happy path: durable background repair

```mermaid
sequenceDiagram
    participant L as ProjectionListener
    participant RS as Replay request store
    participant W as Replay worker
    participant ES as Event stream store
    participant VS as View/sequence stores

    L->>RS: Upsert/merge repair request for view+subject through sequence N
    L-->>L: Complete trigger only after durable request write
    W->>RS: Discover pending request
    W->>W: Acquire request lease and view+subject projection lease
    W->>VS: Read current checkpoint C
    W->>ES: Read ordered sequence range C+1..target
    loop bounded batches
        W->>VS: Project ascending envelopes and advance checkpoint
        W->>RS: Update progress/heartbeat
    end
    W->>RS: Mark completed when checkpoint reaches target
```

Background-repair rules:

1. The request write must happen before the triggering message is completed. If the write fails, abandon or retry the triggering message rather than dead-lettering it immediately.
2. New detections for the same key merge into the same request and raise its target sequence.
3. Workers process a bounded target snapshot. If the target moved while they worked, they continue only after re-evaluating lease, attempt, and checkpoint state.
4. The durable sequence checkpoint is the resumption point. Re-reading stored requests alone is insufficient because a crash may happen after some events were projected.
5. Once a request is parked, later events for that view/subject must not be silently completed forever. The listener needs a health/circuit-breaker decision: keep the repair request visible and either abandon/dead-letter new events or continue merging them into a clearly failing backlog. Silently acknowledging an unbounded backlog is the least safe option.

### Why direct event-stream reads are preferable to republishing

The topic is a fan-out integration boundary. Republishing old events there means every view subscription receives them again, including views that are already correct. It also recreates broker-ordering and dead-letter concerns inside the repair mechanism. Direct reads make replay targeted to the deficient view and subject, allow exact sequence-range validation, and avoid duplicate domain-event publication semantics.

## Sad paths and proposed handling

| Sad path | Why it happens | Risk | Proposed handling |
|---|---|---|---|
| Concurrent replicas detect the same gap | Multiple application instances or competing consumers process the same subscription | Duplicate repair work and duplicate non-idempotent mutations | Single `(view, subject)` lease plus checkpoint re-read after acquisition; idempotent request merge for background repair |
| Normal projection races replay | Replay worker bypasses the session/normal receiver path | Checkpoint regression or out-of-order application | Normal projection and replay must share the same serialization scope for every replay-capable view, not just multi-aggregate views |
| Lock loss or split brain | Lease expiry, long GC pause, network partition, process restart | Two workers believe they own the repair | Prefer compare-and-swap/fencing where storage supports it; document that the current lock abstraction does not expose fencing |
| Lock acquisition waits forever | Current `AcquireLockAsync` has no timeout/cancellation result | Hung message handler or worker | Add timeout/try-acquire semantics or a replay-specific lease with expiry; abandon/retry rather than dead-letter on transient contention |
| Broker message lock expires during inline replay | Repair reads and projects many events | Redelivery starts a second repair | Bound inline replay size; use background repair beyond the threshold; tune max lock renewal only as a secondary measure |
| Missing sequence is absent from the event store | Write-side bug, storage corruption, consistency lag, or incorrect partition lookup | Permanent replay failure if retried blindly | Bounded retry for transient consistency, then park with `MissingSequence` and sequence number; never silently skip |
| Storage reader returns unordered events | Existing reader does not request ordering | Replaying in arbitrary order corrupts order-dependent rows | Require an ordered sequence-range reader and verify contiguity in memory before projecting |
| Replay reader cannot resolve the stream partition | Subject type/parent formatting or partition-locator assumptions differ | Range appears missing even though events exist | Use the exact write-side partition derivation or move that derivation to a shared contract tested against writer behavior |
| Crash after row write before checkpoint write | Row store and sequence store are not transactional | Replay reapplies the event | Require idempotent projections, add an applied-event ledger, or use rebuild semantics for non-idempotent views |
| Duplicate redelivery of checkpointed sequence | Current equality case is not stale | Duplicate projection even without replay | Treat `sequence <= checkpoint` as stale unless a proven multi-event-per-sequence invariant exists |
| Non-idempotent custom mappings | `ConvertUsing` can append to collections or mutate based on existing state | Retries and partial replay change values more than once | Document idempotency as a projector requirement, detect non-idempotent registrations if practical, or require rebuild/applied-event tracking |
| Multi-aggregate row entanglement | One row is affected by events from multiple subjects | Repairing one stream may not reconstruct correct row state | Define row ownership; use row/partition-scoped serialization, restrict supported gap repair, or fall back to rebuild for entangled views |
| Remove/delete events | Replaying removals in the wrong order can delete recreated rows or resurrect deleted rows | Visible data loss or resurrection | Only ordered contiguous repair; if ordering cannot be proven, park rather than apply |
| Deterministic projection failure while replaying | Mapping bug, missing author, bad data, schema mismatch | Endless replay loop as every later event triggers repair | Classify deterministic failure, park the request with event id/sequence, and require operator/code fix before resuming |
| Transient storage failure while replaying | Network, throttling, or service interruption | Unnecessary dead-letters or parked requests | Retry with backoff and heartbeat; retain lease only while progress is being made |
| Hot aggregate keeps appending | New events arrive while replay runs | Catch-up never terminates | Use bounded target snapshots and measure lag; optionally apply backpressure after a configured lag threshold |
| Replay storm across many views | One publication gap is independently detected by several view subscriptions | Storage throttling and lock contention | Per-view requests remain independent, but workers need concurrency limits, jittered retry, and rate control |
| Dead-lettered original is manually redriven after replay | Operators see old DLQ entries and redrive them | Duplicate application or confusing stale outcomes | DLQ runbook must distinguish repair-trigger messages; after successful store-based replay, redrive is unnecessary and should usually be discarded after verification |
| Notification side effects replay | Notification decorator emits `ViewChanged` for successful replayed events | Clients receive duplicate/out-of-order notifications | Decide whether replay suppresses notifications, emits a compact final notification, or marks notifications as replay-originated |
| Author or security lookup changes over time | Replay resolves historical security context through current services | Historically correct row may differ after replay | Prefer envelope data and deterministic mapping; treat external lookup failure as replay-blocking or explicitly versioned behavior |
| Event schema evolution | Old envelope/event shape no longer deserializes or maps | Replay cannot pass an old sequence | Requires compatible serialization, upcasting/migration policy, or operator-guided rebuild; do not skip the event |
| Sequence checkpoint becomes ahead of true state | Prior bug, manual edit, or partial write sequence | Gap repair cannot go backwards because checkpoint says later events are done | Detect with audit/rebuild tooling; ordinary gap repair is invalid and full/row rebuild is required |
| Replay request storage write succeeds but completion fails | Worker/request durable but broker redelivers trigger | Duplicate detection only, not duplicate repair if merged correctly | Request merge must be idempotent; second detection becomes a no-op or target update |
| Replay worker outage after triggers are completed | Listener relies on durable control plane | Projection lag without broker-visible backlog | Emit backlog-age and pending-request metrics/alerts; worker availability becomes part of read-model health |

## Design pressure points in the current codebase

### 1. Sequence checkpoint and projection writes are not atomic

The framework can make replay resumable, but it cannot make the current two-store write exactly once. A crash window remains between row mutation and checkpoint mutation. There are three broad responses:

- accept at-least-once projection and require idempotent mappings;
- add an applied-event or projection-attempt ledger that allows replay to identify already-applied events;
- rebuild affected rows from scratch when uncertainty exists.

The least invasive initial design is to require idempotent mappings and document the crash window, but that is a semantic requirement adopters must understand. A stronger framework-level design should be considered before promising correctness for arbitrary `ConvertUsing` mappings.

### 2. Lock scope does not currently cover all projection paths

The existing concurrency decorator is conditional on multi-aggregate capability. Replay introduces a second processing path even when transport sessions are enabled. If normal projection does not use the same lock key for a single-aggregate view, replay and normal delivery can still race. Either all replay-capable projection needs a `(view, subject)` lock, or the checkpoint store needs an atomic state machine that provides equivalent mutual exclusion.

The current distributed lock abstraction also lacks cancellation, timeout, ownership inspection, and fencing. A lease-based replay request store may therefore be a better control-plane mechanism than using the lock provider as the only correctness primitive.

### 3. Event-stream reading is write-side and aggregate-type oriented

Replay starts from an envelope `Subject`, not a compile-time aggregate type. A subject/range-oriented reader is a better fit than `ReadAllAsync<TAggregate>`. The read model also has no dependency on the write model, and adding one would invert the package boundaries.

A replay implementation likely needs a shared/read-side abstraction shaped like:

```csharp
public interface IProjectionReplayEventReader
{
    Task<IReadOnlyList<EventEnvelope>> ReadSequenceRangeAsync(
        Subject subject,
        int fromSequenceInclusive,
        int toSequenceInclusive,
        CancellationToken cancellationToken);
}
```

The implementation must use the same partition derivation as the writer, query ascending by sequence, and validate sequence contiguity. Whether this belongs in shared kernel abstractions, read-model abstractions, or an infrastructure provider contract is an open package-design decision. It should not require the read model package to reference the write model package.

### 4. Transport sessions reduce but do not eliminate replay

Sessions can preserve ordering for one subject when publication order is correct and messages are not dead-lettered. They do not repair a message that was already dead-lettered, do not help when projection instances bypass the session path, and do not prove anything about non-session transports. Replay must be storage-led rather than session-led.

### 5. Replay settlement policy is part of the design

The current listener dead-letters `Replay`. That makes the gap visible but creates an operational trap: redriving the dead-lettered event after a successful store-based repair can duplicate effects. A new policy should choose deliberately among:

- synchronous success → complete;
- durable repair accepted → complete or defer according to the chosen control-plane contract;
- transient inability to start repair → abandon/retry;
- deterministic repair failure → dead-letter or park with enough metadata;
- repair already parked → circuit-breaker behavior rather than silent infinite completion.

## Open decisions

1. **Mutual-exclusion primitive:** extend distributed locking to all view/subject projection, implement compare-and-swap checkpoint leases, or use both?
2. **Replay durability:** new replay-request table/store, Service Bus control queue, or provider-neutral abstraction with multiple implementations?
3. **Inline threshold:** should size be event count, elapsed time, estimated stream lag, or composition configuration?
4. **Notification semantics:** suppress replay notifications, emit one final notification, or add replay metadata to notification payloads?
5. **Idempotency contract:** documentation-only, startup validation for risky mapping shapes, applied-event ledger, or rebuild-only support for non-idempotent views?
6. **Multi-aggregate views:** per-subject repair, row-scoped repair, or mandatory rebuild when streams are entangled?
7. **Parked backlog behavior:** abandon, dead-letter, or continue merging new events while replay is parked?
8. **Operator controls:** what APIs or tooling are needed to inspect, retry, park, complete, or invalidate a replay request?
9. **Observability:** which metrics and logs are required before this can be safely operated in production?
10. **Package placement:** where should the replay reader, coordinator, request store abstractions, and worker live without weakening read/write package boundaries?

## Suggested implementation slices

If this design is accepted, implement it in vertical slices rather than as one large feature:

1. **Correct detection primitives:** clarify duplicate/stale semantics, expose replay metadata, and add tests for equality, gap, and redelivery behavior.
2. **Ordered subject range reader:** prove the read-side can query contiguous event ranges by subject without a write-model package dependency.
3. **Serialization scope:** define and enforce the `(view, subject)` coordination contract shared by normal projection and replay.
4. **Replay coordinator core:** implement the pure catch-up algorithm with in-memory fakes and exhaustive ordering/failure tests.
5. **Listener integration:** add the synchronous fast path behind composition configuration, including settlement rules.
6. **Durable control plane:** add replay request storage, worker, merging, retry/backoff, parking, and metrics.
7. **Operational hardening:** dead-letter/redrive runbook, replay inspection tooling, backlog alarms, and multi-instance concurrency tests.
8. **Advanced correctness:** applied-event tracking or rebuild support for non-idempotent and multi-aggregate projections.

## Recommendation summary

Use the event store as the replay source, repair at `(view, subject)` granularity, project ascending contiguous sequence ranges through the existing view-mapping rules, and coordinate normal projection and replay through one serialization scope. Prefer a durable background replay control plane for the distributed implementation, optionally accelerated by a bounded inline fast path. Do not republish historical events to the domain topic for routine repair, and do not silently skip event-store sequence holes. Before implementation, resolve the checkpoint/write atomicity and idempotency contract; otherwise replay can be resumable but still not correct for arbitrary projection mappings under crashes.
