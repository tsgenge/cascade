---
id: RR-MB-0006-06
title: Qualify view partition keys with the view type
status: active
risk_tier: high
triggered_by:
  - CRP-MB-0006-06
mission: MB-0006@4
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-21
supersedes: none
superseded_by: none
---

# RR-MB-0006-06: Qualify view partition keys with the view type

## 1. Decision outcome [core]

- **Decision:** “Re: CRP-MB-0006-06 … Option B looks better to me … Take the suggested partition from the View Configuration, but always append with the ViewType.Name.ToLower()?” followed by “OK, lets leave it as always append. I'm not a fan of string acrobatics myself”.
- **Approved option:** CRP-MB-0006-06 Option B, refined so the physical partition key is always the resolved authored partition plus a hyphen plus the invariant-lowercase simple view type name: `<resolved-partition>-<view-type-name>`.
- **Scope of approval:** change view-partition derivation so every view type is physically isolated in the single shared view container even when authors use the same partition format or resolve the same base partition value; preserve logical row IDs, the existing `ViewDocument` shape, the `Type` discriminator, and the exactly-one `IViewContainerDefinition` model; update tests, canonical docs, AI-context guidance, continuity, and merge-readiness evidence. Existing rows do not require migration because the repo owner confirmed no production or test data exists that needs transformation. This does not authorize duplicate simple-view-name composition validation, conditional suffix omission, document-identity hashing, query-service implementation, notification redesign, container-per-view isolation, migration/dual-read compatibility code, or unrelated production changes.

## 2. Rationale and trade-offs [core]

- **Why chosen:** Cosmos item identity includes the partition key as well as the document ID. Qualifying every physical partition with the view type prevents two view types from overwriting one another when they project the same logical row ID into the same authored base partition, while keeping `ViewDocument.Id` equal to the meaningful row ID and avoiding opaque document-identity hashing.
- **Key trade-offs accepted:** physical partition keys change for all newly written/read view rows; notification groups derived from partition keys become view-specific; authors no longer control the final physical partition format completely; redundant type suffixes can appear when an author already included the view name; rollback after rows are written under the new format would require replay or migration even though no current data requires transformation.
- **Rejected and why:** Option A was rejected because type-qualified deterministic document IDs make the physical row identity opaque and still require a persisted-format break. Option C was rejected because it leaves silent data loss possible. Option D was rejected because it reopens the just-approved exactly-one-container composition model and increases container/provisioning complexity. Conditional omission when the resolved partition already contains the view name was rejected by the owner as undesirable “string acrobatics”; the suffix is therefore unconditional. Duplicate simple-view-name validation was explicitly deferred with “No, not now”.

## 3. Constraints and follow-on rules [core]

- MUST:
  - After all existing `[PartitionFormat]` token substitutions, append `-` plus `typeof(TView).Name.ToLowerInvariant()` unconditionally to form the physical storage partition key.
  - Apply the same physical partition-key derivation to projection row queries, saves, and deletes; centralize the derivation in shared partition-location logic so future query-side resolution cannot accidentally diverge.
  - Preserve logical view row IDs as `ViewDocument.Id`; do not hash or otherwise type-qualify document IDs.
  - Preserve the existing `ViewDocument` schema, `Type` discriminator, `Sources` behavior, single shared view-container composition, and exactly-one `IViewContainerDefinition` validation.
  - Treat the change as a direct persisted-format break with no migration, backfill, or dual-read path because the repo owner confirmed: “It's fine, no data in production or test needs transforming. None exists.”
  - Add regression coverage proving that two view types using the same authored base partition and same logical row ID produce different physical partition keys; that explicit, tenant, user, and static token substitution still occurs before suffixing; that suffixing is unconditional even when the authored format already contains the view name; and that save/query/delete paths use the qualified partition.
  - Update canonical read-model documentation and AI-context guidance to describe `[PartitionFormat]` as the authored base format and the final physical key as view-qualified.
  - Re-run required validation and refresh MB-0006 continuity and merge-readiness evidence.
- SHOULD:
  - Keep the implementation localized to read-model partition-location/projection-store tests, docs/AI-context, and ASE artifacts.
  - Keep error/operational documentation explicit that the simple view type name remains part of storage identity assumptions even though duplicate-name validation is not implemented in this mission.
- **Operational limits:** this decision is limited to MB-0006 and PR #44. It does not authorize duplicate simple-view-name validation, migration/backfill/dual-read compatibility code, document identity changes, event-stream storage changes, query-service implementation, notification redesign, decorator/replay/locking redesign, provider persistence factories, SQL/non-document provider redesign, or additional production changes outside the approved partition-qualification correction.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; selected CRP-MB-0006-06 Option B refined to unconditional view-type partition suffixing | high | 2026-12-21T10:55 |
| Tim Genge | Repo owner review/signoff of this high-risk record; direct answer “Approve and implement” | high | 2026-12-21T10:58 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-MB-0006-06.
- **Evidence relied on:** CRP-MB-0006-06 evidence bundle: Devin Review finding, Cosmos item identity shape, `ViewProjectionStore` write/query behavior, shared-container requirement, RR-MB-0006-05 persisted-format constraint, owner design discussion, owner confirmation that no data requires transformation, and owner deferral of duplicate-name validation.
- **Tool outputs:** PR #44 Devin Review comment 4999356449 and reply 4999420113; direct session discussion on 2026-12-21; implementation verification logs `/tmp/mb6-rr6-final-build.log`, `/tmp/mb6-rr6-nonfunctional-tests.log`, `/tmp/mb6-rr6-read-coverage.log`, and `/tmp/mb6-rr6-build-local-skiptests.log`.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific persisted-key correction, not a reusable rule | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | none |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | none |
| Mission Brief (active / template) | add RR-MB-0006-06 to the bounded production-change exception, document view-qualified physical partition keys and the no-migration posture, and bump the active brief version once activated | applied (MB-0006@5) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** drafted from the repo owner’s direct design discussion and answers on 2026-12-21. The owner first selected Option B and asked whether the suffix could be applied in `ProjectionPartitionLocator`; after discussion, the owner rejected conditional omission with “OK, lets leave it as always append. I'm not a fan of string acrobatics myself”. The owner separately confirmed no production or test data needs transformation and answered “No, not now” to duplicate simple-view-name validation. Activated and execution authorized by the repo owner’s direct answer “Approve and implement” on 2026-12-21T10:58. The mission brief was reconciled to version 5 as part of activation. Implementation was completed in commits `9d1931c`, `f25c499`, and `6336562`; local verification evidence is consolidated in CP-MB-0006 and MRP-MB-0006.
