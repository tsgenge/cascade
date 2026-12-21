---
id: CRP-MB-0006-06
title: Shared view-container document identity collisions
status: open
owner: Devin
target_role: Repo owner
risk_tier: high
urgency: blocking
trigger: WR-cascade-dotnet T-1 / RR-MB-0006-05 persisted-format constraint conflict; PR #44 Devin Review comment 4999356449
mission: MB-0006@4
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: none
created: 2026-12-21
---

# CRP-MB-0006-06: Shared view-container document identity collisions

## Decision statement

How should view rows be isolated now that RR-MB-0006-05 requires one infrastructure-owned view container per endpoint, given that the current Cosmos document identity is only row `Id` + partition key and two views can legitimately use the same logical row ID and partition?

## Minimal context

- **Relevant constraint:** RR-MB-0006-05 requires exactly one registered `IViewContainerDefinition` per endpoint and explicitly says to preserve the current document persistence format. WR-cascade-dotnet T-1 makes any persisted/storage-schema change high-risk and blocking without repo-owner approval.
- **Review evidence:** Devin Review comment 4999356449 on PR #44 identifies that multiple views in the approved single container can overwrite each other when they use the same row ID and partition. This is not hypothetical: a common projection pattern is for `OrderView` and `OrderSummaryView` both to use the order ID as their logical row ID and the same order/tenant partition format.
- **Current implementation:** `ViewProjectionStore<TView,TContainer>` creates `ViewDocument` with `Id = p.Id` and `PartitionKey = partition.Value`; `Type = typeof(TView).Name` is stored as a data field but is not part of Cosmos item identity. Cosmos item identity is document ID plus partition key, so the second view's upsert replaces the first view's document. Queries filter by `c.type`, so the overwritten view subsequently cannot find its row.
- **Why implementation is not authorized:** every durable fix found so far either changes stored document identity/partitioning, reopens the exactly-one-container composition decision, or accepts a documented data-loss constraint. Those alternatives are outside the approved RR-MB-0006-05 envelope and cannot be implemented unilaterally.
- **Impacted modules:** `ViewProjectionStore`, `ViewDocument`, partition/row locator behavior, Cosmos persistence tests, migration/backward-compatibility guidance, projection composition docs, and potentially RR-MB-0006-05 itself.

## Options and trade-offs

### Option A: Accept and document the collision constraint

- **What:** keep the current persistence identity unchanged. Document that every logical row ID + partition key must be unique across all views sharing the endpoint's one view container, and optionally add best-effort validation/guidance where feasible.
- **Pros:** no persisted-format change; no migration; smallest implementation; preserves RR-MB-0006-05 exactly as approved.
- **Cons:** the failure mode is silent row replacement/data loss; the constraint is difficult or impossible to enforce statically because row IDs are event-derived; common same-entity summary/detail view designs remain unsafe; this knowingly ships a correctness hazard.
- **Risk / cost / timeline:** very low implementation cost, high operational correctness risk.
- **Blast radius:** all consumers with multiple views keyed by the same entity ID in one container.
- **Rollback:** not applicable; no behavior change.

### Option B: Namespace document identity by view type while preserving logical row ID and partition

- **What:** keep `TView.Id` unchanged as the logical/public row ID inside the view payload, but derive the stored `ViewDocument.Id` deterministically from both view type and logical row ID (for example a stable deterministic GUID derived from `typeof(TView)` plus `p.Id`). Use that storage identity consistently for reads, writes, deletes, and cache associations. Partition keys remain unchanged.
- **Pros:** directly prevents cross-view replacement; preserves existing partition distribution and partition-format semantics; keeps logical row IDs and query behavior stable; localized to view-document identity/store behavior; does not reopen the single-container composition model.
- **Cons:** changes persisted document IDs, so existing rows written with raw logical IDs would be orphaned unless a migration, dual-read/upgrade, or explicit breaking-change migration path is approved; deterministic GUID derivation must be collision-resistant enough and stable across type renames/assembly-qualified naming choices; requires careful regression coverage and documentation.
- **Risk / cost / timeline:** medium implementation cost and high governance risk because it is a persisted-format/storage-identity change under T-1.
- **Blast radius:** Cosmos read-model persistence and all existing consumers with persisted view rows.
- **Rollback:** revert the identity derivation, but rows written under the new identity would need dual-read or migration handling if rollback occurs after release.

### Option C: Namespace partition keys by view type

- **What:** keep `ViewDocument.Id = p.Id` but prefix or otherwise incorporate the view type into the stored partition key, while preserving the original logical partition value in a separate field if needed.
- **Pros:** conceptually simple isolation; no need to derive a composite GUID; reads/writes/deletes can use the same namespaced partition consistently.
- **Cons:** changes partition-key cardinality/distribution and the operational meaning of partition formats; existing rows are orphaned without migration; consumers or operations inspecting Cosmos partitions will see behavior different from documented partition formats; still a persisted-format change under T-1.
- **Risk / cost / timeline:** medium implementation cost, high operational/migration risk.
- **Blast radius:** Cosmos partitioning, view persistence, migration/runbooks, and consumer operations.
- **Rollback:** revert the partition transformation, with the same post-release migration concern as Option B.

### Option D: Reopen single-container composition and support view-specific containers

- **What:** amend or supersede RR-MB-0006-05 so infrastructure can register multiple view containers or select a container per view while keeping selection infrastructure-owned. Consumers could isolate view types by container when collision risk exists.
- **Pros:** avoids persisted document identity migration for isolated containers; restores a practical escape hatch for high-cardinality or large views; can preserve current document format within each container.
- **Cons:** contradicts the just-approved exactly-one view-container model and requires another public composition redesign; does not by itself prevent collisions when multiple views still share a container; additional registration/discovery complexity and validation are required.
- **Risk / cost / timeline:** medium-high design cost and medium implementation risk because it reopens a high-risk owner decision rather than extending it narrowly.
- **Blast radius:** shared storage abstractions, Cosmos bootstrap, read composition, consumer configuration, docs, and future providers.
- **Rollback:** restore exactly-one registration validation and remove any per-view registration surface.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Devin Review finding | PR review | Shared single-container writes can replace rows across view types when logical row ID + partition match | PR #44 comment 4999356449 |
| Current write identity | source inspection | `ConvertToDocuments` creates `ViewDocument` with `Id = p.Id` and `PartitionKey = partition.Value`; `Type` is only a field | `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs` lines 130-154 |
| Current read dependency | source inspection | queries filter `c.type = @type`, so a replacement by another view makes the overwritten view's row disappear from subsequent queries | `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs` lines 84-120 |
| Document contract | source inspection | `IDocument.Id` is a `Guid`; simple string prefixing is not available without either deterministic GUID derivation or a broader document contract change | `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/IDocument.cs` |
| Single-container decision | resolution record | RR-MB-0006-05 requires exactly one view-container registration and explicitly constrains implementation to preserve the current document persistence format | `ase/missions/MB-0006/resolutions/RR-MB-0006-05-view-container-composition.md` |
| Current verification | CI/test evidence | implementation head `e55bad6` passed full CI including the Service Bus integration test, but no existing test covers two views sharing logical row ID and partition in one Cosmos container | GitHub run 50772023090 |

## Blast radius and rollback

- **What can break:** existing read-model rows, Cosmos partition behavior, view queries/deletes, consumer migration expectations, and the approved single-container composition contract.
- **Who is affected:** all consumers using framework view persistence, especially multiple views projected from the same entity IDs. Because MB-0006 is not merged, the composition API itself is still internal to this branch, but `ViewProjectionStore` persistence behavior is pre-existing framework behavior.
- **Rollback plan:** depends on the selected option. Option A has no rollback. Options B/C require a migration or compatibility plan before release and potentially dual-read rollback handling. Option D is a code/API rollback of the exactly-one validation but may require consumer configuration migration.

## Recommendation and question

- **Recommended:** Option B, if the repo owner accepts a persisted storage-identity correction under T-1. It is the narrowest durable fix that preserves the approved single-container model and existing partition semantics. The implementation should include an explicit migration/compatibility decision before coding because existing rows use unnamespaced document IDs.
- **Question:** Select Option A (accept/document the collision constraint), Option B (namespace document identity by view type, with an owner-approved migration/compatibility approach), Option C (namespace partition keys), or Option D (reopen single-container composition and support view-specific containers)? If Option B is selected, please also choose whether backward compatibility requires dual-read/in-place upgrade support or whether an explicit migration/breaking-change note is acceptable.

## Follow-up

- None yet; awaiting repo-owner decision.
