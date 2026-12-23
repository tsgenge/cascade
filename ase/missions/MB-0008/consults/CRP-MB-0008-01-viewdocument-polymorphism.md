---
id: CRP-MB-0008-01
title: ViewDocument polymorphic view serialization boundary
status: resolved
owner: agent (MB-0008 execution)
target_role: repo owner
risk_tier: high
urgency: blocking
trigger: WR-cascade-dotnet T-1; MB-0008 §6-7 persisted Cosmos JSON/provider-semantics escalation
mission: MB-0008@2
continuity_pack: ase/missions/MB-0008/continuity/CP-MB-0008.md
resolution: ase/missions/MB-0008/resolutions/RR-MB-0008-01-cosmos-viewdocument-serialization.md
created: 2026-12-22
---

# CRP-MB-0008-01: ViewDocument polymorphic view serialization boundary

## Decision statement

Decide whether MB-0008 may correct the additive persisted representation of view-specific properties in Cosmos `ViewDocument` so projection-generated rows can round-trip and be queried, or whether the current lossy/non-round-tripping JSON must be preserved exactly even though that blocks the approved dual-provider conformance properties.

## Minimal context

- **Relevant brief excerpts:** MB-0008 §1 requires Cosmos `ViewDocument` JSON shape preservation and provider conformance over model properties such as strings; §5 requires integration seeds produced through production projection utilities; AC-12 requires every operator against both providers; AC-14 requires golden Cosmos JSON compatibility; §7 makes persisted-format changes beyond the approved logical notification-source refactor a T-1 escalation.
- **Constraints:** no persisted Cosmos JSON change without owner resolution; no independently hand-seeded query fixtures; no weakening shared operator semantics; physical document types must become provider-internal.
- **Impacted modules:** `CascadeEsdm.Storage.CosmosDb` serialization/projection persistence, `CascadeEsdm.ReadModel` projection storage, shared provider-conformance seeds, golden Cosmos JSON evidence.

## Options and trade-offs

### Option A: Approve additive view-property completion using typed provider documents

- **What:** Permit the Cosmos provider to serialize/deserialize the view through a typed provider document (`ViewDocument<TView>` or equivalent) so runtime `TView` properties are written and read without adding a `$type` discriminator. Existing JSON field names, casing, metadata, sources, groups, partition key, `_etag`, and `_ts` remain unchanged; new writes additionally include the concrete view properties that the current implementation drops. Existing rows remain readable because missing custom properties deserialize as defaults.
- **Pros:** smallest viable correction; no discriminator or type-name wire-format redesign; old documents remain readable; enables production projection-generated seeds and all required string/array/range/pattern operators; keeps physical serialization inside Cosmos.
- **Cons:** new documents contain additive custom view properties, so byte-for-byte comparison with today's lossy golden JSON is not identical for rows with custom properties; requires an explicit persisted-format resolution and careful regression evidence.
- **Risk / cost / timeline:** medium implementation cost within the already approved provider refactor; low migration cost because the change is additive and backward-readable; no estimate beyond that.
- **Blast radius:** Cosmos view persistence and read-side projection/query integration only; event/message wire formats unchanged.
- **Rollback:** revert the typed document serialization change and restore the prior interface-typed document, accepting the previous data-loss/non-round-trip behavior.

### Option B: Preserve the exact current lossy JSON and change the mission scope

- **What:** Treat the captured baseline JSON as immutable, do not persist custom view properties, and re-scope or reject the dual-provider conformance requirements that need those properties.
- **Pros:** absolutely preserves the observed baseline bytes for existing fields; no T-1 format correction.
- **Cons:** production projection-generated rows cannot round-trip concrete view data, string containment/regex conformance cannot use ordinary model string properties, and AC-12/AC-14 cannot both pass; this requires changing approved acceptance properties rather than implementing MB-0008.
- **Risk / cost / timeline:** high product risk because projection data remains lossy; low immediate implementation cost but significant mission rework.
- **Blast radius:** mission scope, querying capability, projection correctness, documentation.
- **Rollback:** not applicable; the lossy behavior remains.

### Option C: Preserve legacy documents and add a provider-internal query replica

- **What:** Keep writing the exact legacy `ViewDocument` shape while writing a second provider-internal, fully typed query/projection replica containing concrete view data.
- **Pros:** leaves the legacy artifact byte-compatible and enables querying from the replica.
- **Cons:** duplicates every projection write/read path, introduces consistency and failure-mode complexity, still adds new persisted artifacts, and does not repair legacy projection load/delete round-trips without making the replica authoritative.
- **Risk / cost / timeline:** high implementation and consistency cost; high operational risk from dual-write divergence; no estimate beyond that.
- **Blast radius:** Cosmos projection storage, query storage, integration seeding, failure semantics, and future maintenance.
- **Rollback:** remove replica writes/readers and return to the legacy lossy document path.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Baseline `dotnet build Cascade.Esdm.slnx --configuration Release` | build log | passed, exit 0 | `artifacts/mb-0008-entry/baseline-build.log` (generated, not committed) |
| Baseline `dotnet test Cascade.Esdm.slnx --configuration Release --no-build` | test log | passed, exit 0; 127 + 13 + 100 + 159 + 291 tests passed | `artifacts/mb-0008-entry/baseline-test.log` (generated, not committed) |
| Docker/Rancher availability | environment log | Docker server 29.9.2 available | `artifacts/mb-0008-entry/docker.txt` (generated, not committed) |
| Current `ViewDocument` serialization capture | repro artifact | custom `Name` and `Tags` properties absent; no `$type` discriminator present | `artifacts/mb-0008-entry/cosmos-viewdocument-golden.json` and `artifacts/mb-0008-entry/viewdocument-serialization-repro.txt` (generated, not committed) |
| Current deserialization repro | repro artifact | `NotSupportedException`: interface/abstract deserialization unsupported for `IView` at `$.view` | `artifacts/mb-0008-entry/viewdocument-serialization-repro.txt` (generated, not committed) |
| Serializer source inspection | source review | `DefaultSerialisationSettings.UsingTypeQualifiedName` registers a polymorphic converter for `IDomainEvent`, not `IView`; `ViewDocument.View` is typed as `IView` | `src/contracts/CascadeEsdm.Contracts/Serialisation/DefaultSerialisationSettings.cs`; `src/read/CascadeEsdm.ReadModel/Projecting/ViewDocument.cs` |

## Blast radius and rollback

- **What can break:** consumers or tests that assume concrete view properties are absent from Cosmos JSON; deserialization of pre-existing rows if the discriminator/type encoding is changed incompatiblely; golden-file comparisons that encode the current lossy behavior.
- **Who is affected:** Cosmos read-model users and integration tests only under Option A; all adopters of the approved query mission under Options B/C.
- **Rollback plan:** prefer an additive typed-document correction with no discriminator so existing rows remain readable; keep the pre-change golden artifact and serializer repro as regression evidence and revert the provider document typing if the resolution is reversed.

## Recommendation and question

- **Recommended:** Option A, because it is the smallest backward-readable correction that enables the already approved production-projection seed and provider-conformance model without introducing a discriminator, sidecar consistency problem, or mission-scope reduction.
- **Question:** Do you approve Option A (typed additive Cosmos view-property completion) for MB-0008, or require Option B/C?

## Follow-up

- **Status:** resolved by RR-MB-0008-01 on 2026-12-22.
- **Owner decision:** Tim Genge directed use of `CosmosJsonNetSerializer` with `DefaultSerialisationSettings.UsingTypeQualifiedName` during bootstrap and stated that he sees no problem with the approach.
- **Implementation note:** the serializer settings alone do not polymorphically deserialize `IView` because no `IView` converter is registered. The approved outcome is implemented with provider-internal typed `CosmosViewDocument<TView>`, preserving the no-`$type` Option A shape while allowing concrete view properties to round-trip.
