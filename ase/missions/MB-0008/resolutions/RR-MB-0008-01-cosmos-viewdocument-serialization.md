---
id: RR-MB-0008-01
title: Authorize Cosmos typed additive view serialization correction
status: active
risk_tier: high
triggered_by:
  - CRP-MB-0008-01
mission: MB-0008@2
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-22
supersedes: none
superseded_by: none
---

# RR-MB-0008-01: Authorize Cosmos typed additive view serialization correction

## 1. Decision outcome [core]

- **Decision:** authorize the Cosmos persisted-view correction using the `CosmosJsonNetSerializer` configured with `DefaultSerialisationSettings.UsingTypeQualifiedName` during Cosmos bootstrap, with the physical view document owned by the Cosmos provider.
- **Approved option:** CRP-MB-0008-01 Option A, as directed by the repo owner.
- **Scope of approval:** Cosmos view persistence may write the concrete view's public properties in addition to the existing envelope fields so projection-generated rows round-trip and can be queried. Existing envelope field names, casing, metadata, sources, groups, partition key, `_etag`, and `_ts` remain compatible. Existing rows that lack custom properties remain readable with default values. This approval is limited to the Cosmos read-model persistence path required by MB-0008; it does not authorize event/message format changes or a broader serialization redesign.

## 2. Rationale and trade-offs [core]

- **Why chosen:** the baseline interface-typed document is objectively lossy: concrete view properties are omitted and `ViewDocument.View` cannot deserialize as `IView`. The owner explicitly directed use of `DefaultSerialisationSettings.UsingTypeQualifiedName` through `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosJsonNetSerializer.cs` during bootstrap and stated that he sees no problem with that approach.
- **Implementation clarification:** inspection shows `UsingTypeQualifiedName` registers polymorphic conversion for `IDomainEvent`, not `IView`. The approved outcome is therefore implemented with a provider-internal typed `CosmosViewDocument<TView>`: the Cosmos serializer is still the bootstrap serializer and uses the type-qualified-name settings, while the static generic view type allows concrete properties to round-trip without adding an `$type` discriminator or changing shared contract serialization. This is the smallest faithful implementation of the owner's selected direction and CRP Option A.
- **Key trade-offs accepted:** newly written Cosmos documents contain additive custom view properties that the previous lossy writer omitted. Golden JSON evidence must therefore compare stable envelope semantics while recording the intentional additive payload correction.
- **Rejected and why:** preserving the exact lossy JSON would make production projection-generated seeds unable to satisfy the approved provider-conformance properties. A discriminator-based `IView` converter is not needed for the approved outcome and would be a broader persisted-shape change than necessary.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Keep `CosmosViewDocument<TView>` and related physical serialization details internal to `CascadeEsdm.Storage.CosmosDb`.
  - Configure Cosmos bootstrap to use `CosmosJsonNetSerializer` unless explicitly supplied, using `DefaultSerialisationSettings.UsingTypeQualifiedName` as its default settings.
  - Preserve the existing document envelope names/casing and partition key semantics.
  - Prove old-shape rows missing custom properties remain readable, new rows include custom properties, and no `$type` discriminator is introduced.
  - Prove projection-generated seeds and all required operators against the real Cosmos emulator before merge readiness.
- MUST NOT:
  - Change event, message, schema, notification-group, or write-model persistence formats under this RR.
  - Add a shared `IView` polymorphic converter or `$type` discriminator as part of this correction.
  - Use hand-written query fixtures as a substitute for production projection-generated integration seeds.
- SHOULD:
  - Keep the additive correction narrow and update the golden evidence and docs to describe the backward-readable format correction.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; selected the Cosmos serializer/type-qualified-name approach in session | high | 2026-12-22T13:00Z |
| Tim Genge | Repo owner; stated "I don't see a problem using this approach." | high | 2026-12-22T13:00Z |

## 5. Linked artifacts and evidence [core]

- **Triggering pack:** CRP-MB-0008-01.
- **Owner direction:** "Cosmos client should be configured with ... DefaultSerialisationSettings.UsingTypeQualifiedName in ... CosmosJsonNetSerializer.cs during bootstrap ... I don't see a problem using this approach."
- **Evidence relied on:** CRP-MB-0008-01 baseline golden JSON and serializer repro showing omitted custom properties and interface deserialization failure.
- **Implementation evidence:** `CosmosViewDocumentSerializationTests` proving concrete properties round-trip, old-shape omission remains readable, and no `$type` discriminator is written. Emulator conformance evidence is captured in the MB-0008 execution logs.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific persisted-format correction | applied (no change) |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | applied (no change) |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | applied (no change) |
| Mission Brief (active / template) | MB-0008 resolutions list updated to include this active RR | applied |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** created from the repo owner's explicit CRP response. The implementation clarification is recorded here so future reviewers do not mistake the absence of an `IView` `$type` converter for non-compliance with the owner's serializer directive.
