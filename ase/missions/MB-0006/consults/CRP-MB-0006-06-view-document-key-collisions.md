---
id: CRP-MB-0006-06
title: View-document key collisions in a shared view container
status: resolved
owner: Devin
target_role: Repo owner
risk_tier: high
urgency: blocking
trigger: Devin Review BUG_pr-review-job-8d52b3b3f953454abf233634101227d1_0001 on PR #44 / RR-MB-0006-05 implementation review
mission: MB-0006@4
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: RR-MB-0006-06
created: 2026-12-21
---

# CRP-MB-0006-06: View-document key collisions in a shared view container

## Decision statement

How should view rows be uniquely keyed when multiple projected view types share the single infrastructure-owned Cosmos view container introduced by RR-MB-0006-05?

## Minimal context

- **Relevant brief excerpts:** MB-0006 requires one projection listener to fan out one event topic to multiple per-view projectors. MB-0006 §7 escalates changes to existing production behavior and persisted formats beyond active resolution scope.
- **Human/automation feedback:** Devin Review on PR #44 reported that when two views use the same row ID and partition key, both writes go to the single Cosmos view container and the second write replaces the first because `ViewProjectionStore<TView,TContainer>` uses the row ID directly as `ViewDocument.Id`; `ViewDocument.Type` is only a query discriminator, not part of the Cosmos key.
- **Concrete failure case:** two view types both project the same subject ID as their row ID and resolve the same partition key. Processing the same event for both views produces two `ViewDocument` instances with the same `Id`/`PartitionKey` in the same container; the second upsert overwrites the first, so one view row is lost.
- **Constraints:** RR-MB-0006-05 approved exactly one `IViewContainerDefinition` per endpoint and explicitly said to preserve the current document persistence format. Changing the stored document identity or partition-key semantics therefore exceeds the active resolution. The repo owner has separately said there is no known wild usage of the legacy `WithViews` projection composition, but that does not by itself authorize a persisted-format change.
- **Impacted modules:** `ViewProjectionStore`, `ViewDocument`, projection composition tests, Cosmos integration/functional coverage, query/documentation examples, and potentially migration/replay guidance.

## Options and trade-offs

### Option A: Type-qualified deterministic document IDs

- **What:** keep the public view row ID and existing `ViewDocument` schema unchanged, but derive the stored `ViewDocument.Id` deterministically from the view type plus the row ID (for example, a stable hash of type full name and row ID). Continue storing the original row ID on `ViewDocument.View.Id`. Queries already filter by `Type` and view fields; delete uses the stored document ID returned by the query.
- **Pros:** minimal implementation; preserves the existing document schema, partition-key semantics, one-container design, and public `IView.Id` contract; allows multiple view types to project the same logical row ID into one container without overwriting each other; no new storage abstraction or public composition API.
- **Cons:** changes the physical document identity generation in an existing production store; rows already written with raw IDs would not be found for update/delete unless migrated or replayed; requires careful deterministic GUID/hash implementation and regression coverage.
- **Risk / cost / timeline:** medium implementation cost and high compatibility risk if existing projection data matters; low migration risk if the owner's no-known-wild-usage assessment covers all projection consumers.
- **Blast radius:** all rows written through `ViewProjectionStore` after deployment; query code that relies on physical document IDs rather than `view.id` (none has been identified in this repository).
- **Rollback:** restore raw row IDs as document IDs. Rows written with type-qualified IDs would then require migration/replay or dual-read handling.

### Option B: Type-qualified partition keys

- **What:** automatically include the view type in the resolved partition key, or require/validate that every view's `PartitionFormat` produces a type-unique partition namespace.
- **Pros:** physical document IDs can remain row IDs; separation is explicit in the Cosmos partitioning model; implementation is conceptually simple.
- **Cons:** changes partition-key semantics for every view and query consumer; can increase partition count and alter distribution; migration/replay is required for existing rows; validation cannot reliably prove uniqueness for dynamic tenant/user/partition formats without imposing a rigid naming convention.
- **Risk / cost / timeline:** high compatibility and operational risk with medium implementation cost.
- **Blast radius:** all stored view rows and all consumers constructing query partition keys.
- **Rollback:** restore prior partition formats; rows written under type-qualified partition keys would not be visible to old queries without migration/replay.

### Option C: Documented unique-key constraint without changing persistence

- **What:** preserve the current raw-row-ID document key exactly; document that consumers must ensure `(row ID, partition key)` is unique across every view type sharing the view container, and optionally add best-effort composition validation where statically possible.
- **Pros:** no persisted-format or migration impact; smallest implementation; keeps RR-MB-0006-05 exactly as written.
- **Cons:** the failure mode remains silent data loss for a natural projection pattern (two views keyed by the same aggregate ID); static validation cannot prove row-ID uniqueness because row IDs are event-dependent; this leaves the review-identified correctness bug unresolved.
- **Risk / cost / timeline:** very low implementation cost but high correctness risk.
- **Blast radius:** all consumers with multiple projections sharing aggregate row IDs and partition keys.
- **Rollback:** not applicable.

### Option D: Reintroduce container-per-view isolation

- **What:** relax or replace the exactly-one view-container rule so separate view types can be isolated in separate containers, while keeping infrastructure ownership of container registration/selection.
- **Pros:** avoids changing existing document identity or partition semantics; restores the isolation previously available through per-view container type arguments.
- **Cons:** contradicts the active RR-MB-0006-05 exactly-one-container design; requires a new public/infrastructure composition model for mapping views to containers; increases Cosmos container/provisioning complexity and reopens the design the owner has just settled.
- **Risk / cost / timeline:** medium-high design cost and medium implementation risk.
- **Blast radius:** infrastructure composition, read composition, deployment/provisioning guidance, and all projection consumers.
- **Rollback:** return to the exactly-one marker model; no persisted migration if rows were already isolated.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Devin Review finding | automated review | Two views using the same row ID and partition key overwrite each other in the shared view container | PR #44, `BUG_pr-review-job-8d52b3b3f953454abf233634101227d1_0001` |
| Stored key shape | source inspection | `ViewDocument.Id` is a `Guid`; Cosmos uses document ID plus partition key as the item identity | `src/read/CascadeEsdm.ReadModel/Projecting/ViewDocument.cs`; `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosContainer.cs` |
| Write behavior | source inspection | `ConvertToDocuments` assigns `Id = p.Id` and `Type = typeof(TView).Name`; type is not part of the key | `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs` lines 130-154 |
| Query behavior | source inspection | queries filter `c.type = @type`, so type separation is only logical after documents are read, not physical key isolation | `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs` lines 84-118 |
| Shared-container requirement | active resolution | exactly one `IViewContainerDefinition` implementation is discovered and used for every view projection store | RR-MB-0006-05; `src/read/CascadeEsdm.ReadModel/Composition/ProjectionBuilder.cs` lines 53-63 and 89-120 |
| Existing-format constraint | active resolution | RR-MB-0006-05 says to preserve the current document persistence format, so key/persistence correction was not implemented without owner decision | RR-MB-0006-05 §3 |

## Blast radius and rollback

- **What can break:** compatibility with existing view rows, projection update/delete behavior, query assumptions, Cosmos partitioning behavior, and migration/replay requirements.
- **Who is affected:** any consumer using the pre-existing projection store, and all future consumers of the single shared view container.
- **Rollback plan:** depends on the selected option. Option A rollback is code-simple but data written under type-qualified IDs requires migration/replay or compatibility handling. Option C requires no rollback but accepts the correctness risk.

## Recommendation and question

- **Recommended:** Option A, because it is the smallest correctness-preserving change that keeps the approved single-container infrastructure model and existing document schema/partitioning shape. The compatibility risk appears low if the owner's no-known-wild-usage assessment covers projection consumers, but because it changes physical document identity it requires explicit approval despite that assessment.
- **Question:** Approve Option A (type-qualified deterministic document IDs), Option B (type-qualified partition keys), Option C (document the unique-key constraint without code change), or Option D (reintroduce container-per-view isolation)?

## Follow-up

- **Tim Genge, Repo owner, 2026-12-21, direct session discussion:** “Re: CRP-MB-0006-06 … Option B looks better to me … Take the suggested partition from the View Configuration, but always append with the ViewType.Name.ToLower()?” Agent response: yes, with invariant-lowercasing and preferably centralized shared partition-location logic; migration/compatibility posture still required explicit owner direction.
- **Tim Genge, Repo owner, 2026-12-21, direct session answer:** “OK, lets leave it as always append. I'm not a fan of string acrobatics myself”. Response: conditional omission when the authored/resolved partition already contains the view name is rejected; the type suffix is unconditional.
- **Tim Genge, Repo owner, 2026-12-21, direct compatibility answer:** “It's fine, no data in production or test needs transforming. None exists.” Response: the direct partition-format break may proceed without migration, backfill, or dual-read compatibility code.
- **Tim Genge, Repo owner, 2026-12-21, direct validation answer:** selected “No, not now” for duplicate simple-view-name composition validation. Response: no duplicate-name validator is authorized by this decision; the pre-existing simple-name assumption may be documented but not enforced here.
- **Agent response, 2026-12-21:** draft `RR-MB-0006-06` was created at `ase/missions/MB-0006/resolutions/RR-MB-0006-06-view-partition-key-qualification.md`.
- **Tim Genge, Repo owner, 2026-12-21T10:58, direct activation answer:** “Approve and implement”. Response: RR-MB-0006-06 activated; this CRP is resolved; implementation of the approved partition qualification is authorized and queued.
- **Agent completion note, 2026-12-21T11:38:** approved partition qualification implemented in commit `9d1931c` with regression coverage; canonical documentation/AI-context completed in `f25c499` and `6336562`; local verification is consolidated in CP-MB-0006 and MRP-MB-0006. Current-head PR checks remain the remaining external confirmation.
