---
id: RR-MB-0006-05
title: Cosmos-owned view-container composition through marker registration
status: active
risk_tier: high
triggered_by:
  - CRP-MB-0006-05
mission: MB-0006@4
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-21
supersedes: none
superseded_by: none
---

# RR-MB-0006-05: Cosmos-owned view-container composition through marker registration

## 1. Decision outcome [core]

- **Decision:** “CRP-MB-0006-05, I select option B, sorry NOT option A, doh”
- **Approved option:** CRP-MB-0006-05 revised Option B — Cosmos-owned single view-container composition discovered through exactly-one `IViewContainerDefinition` marker registration.
- **Scope of approval:** move view-container selection out of read-model composition by adding a shared view-container marker abstraction and Cosmos `WithViewContainer` bootstrap, removing container arguments from `UsingProjection` view registration and assembly scanning, narrowing `ViewProjectionStore` to the view-container marker, using the single registered marker implementation type when registering each view-specific projection store, and validating zero/multiple marker registrations during bootstrapping. Update tests, canonical docs, AI-context guidance, and merge-readiness evidence. This does not authorize decorator redesign, replay implementation, distributed-locking implementation, telemetry redesign, a provider-owned persistence factory, event-stream container redesign, or unrelated production changes.

## 2. Rationale and trade-offs [core]

- **Why chosen:** the revised Option B makes Cosmos own Cosmos container selection while keeping read bootstrapping infrastructure-independent. It distinguishes view containers from event-stream containers through a marker abstraction, but retains the existing `IPartitionedContainer<TContainer>` implementation shape and Cosmos open-generic registration, avoiding the broader type-erased-store or provider-factory refactor originally considered.
- **Key trade-offs accepted:** read composition still uses the document-container abstraction family rather than becoming fully storage-shape-agnostic; exactly one view-container registration is supported per endpoint/application composition; `UsingProjection` view registration and assembly-scanning public API shapes change before the mission ships; service registration must expose one discoverable container implementation type for composition.
- **Rejected and why:** Option A was rejected because it leaves container selection in read composition even though the repo owner identifies that as an infrastructure concern. Option C was rejected as too broad for this mission because a provider-owned persistence factory would require a larger shared-abstraction and provider contract refactor. The original type-erased view-storage variant of Option B was revised downward because the marker/constraint/registered-type mechanism is sufficient.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Add `IViewContainerDefinition` as a shared storage marker abstraction parallel to `IEventStreamContainer`, inheriting `IDocumentContainerDefinition` unless implementation evidence shows that inheritance is impossible.
  - Add `CosmosStorageBuilder.WithViewContainer<TContainer>()` so Cosmos infrastructure owns selection of the view-container type.
  - Register the configured view-container type as `IViewContainerDefinition` in a way that exposes the implementation type to composition; do not require read-model bootstrapping to name the container.
  - Keep event-stream container registration distinct from view-container registration through the separate marker abstractions.
  - Remove container arguments from the `UsingProjection`/`ProjectionBuilder` public registration surface, including generic, non-generic, and assembly-scanning forms.
  - Narrow `ViewProjectionStore<TView,TContainer>` to `where TContainer : IViewContainerDefinition` while retaining its existing `IPartitionedContainer<TContainer>` dependency and persistence behavior.
  - During projection composition, inspect `IViewContainerDefinition` registrations, require exactly one discoverable registered container implementation type, and use that type when closing/registering each view-specific `IViewProjectionStore<TView>` as `ViewProjectionStore<TView,TContainer>`.
  - Throw a bootstrapping exception when no view-container type is registered or more than one is registered; do not defer this failure to first projection use.
  - Preserve the existing Cosmos open-generic `IPartitionedContainer<>`/`IPagedContainer<>` registrations and the current document persistence format.
  - Add regression coverage for successful containerless view registration, missing view-container registration, multiple view-container registrations, use of the registered marker implementation type, assembly scanning, event-stream/view-container distinction, and Cosmos `WithViewContainer` bootstrap validation/registration.
  - Update canonical docs, package examples, and AI-context text so consumers configure the view container in infrastructure rather than read composition.
  - Re-run required validation and refresh MB-0006 merge-readiness evidence.
- SHOULD:
  - Keep the implementation localized to shared storage abstractions, Cosmos storage composition, read-model composition/projection store constraints, tests, docs/AI-context, and ASE artifacts.
  - Keep validation messages actionable by naming `WithViewContainer` and the exactly-one registration requirement.
  - Coordinate implementation ordering with RR-MB-0006-04 so configuration-cardinality validation and view-container validation compose cleanly at the projection composition boundary.
- **Operational limits:** this decision is limited to MB-0006 and PR #44. It does not authorize keyed/multiple view containers, provider-specific persistence factories, changes to event-stream container selection, persisted document-format changes, or SQL/non-document provider redesign. Any additional pre-existing defect outside this exact composition correction path requires a new consult unless it is a routine correction necessary to prove this approved behavior.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; selected revised Option B in direct corrected session answer | high | 2026-12-21T08:45 |
| Tim Genge | Repo owner review/signoff of this high-risk record before activation; direct answer “Approve RR-MB-0006-04 and RR-MB-0006-05: activate them but do not implement. I'll implement under a new agent.” | high | 2026-12-21T08:53 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-MB-0006-05.
- **Evidence relied on:** CRP-MB-0006-05 evidence bundle: owner review comment, owner design iteration, source inspection of current read/store coupling, phantom-generic evidence, Cosmos registration behavior, existing marker pattern, dependency direction, and focused composition verification.
- **Tool outputs:** PR #44 discussion r4988777609 and Devin reply comment 4988976247; current verification evidence referenced by CP-MB-0006.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific composition correction, not a reusable rule | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | none |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | none |
| Mission Brief (active / template) | active MB-0006 updated to version 4 to include RR-MB-0006-05 in the bounded production-change exception and record infrastructure-owned view-container composition | applied (MB-0006@4) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** created from the repo owner's corrected direct answer to CRP-MB-0006-05. An immediately preceding interrupted message selected Option A, but the owner corrected it before any agent action: “CRP-MB-0006-05, I select option B, sorry NOT option A, doh”. This record therefore treats revised Option B as the sole decision. Activated by the repo owner’s direct answer “Approve RR-MB-0006-04 and RR-MB-0006-05: activate them but do not implement. I'll implement under a new agent.” on 2026-12-21T08:53. The mission brief was reconciled to version 4 as part of activation. No implementation was performed because the instruction limited this session to activation and stated implementation would occur under a new agent.
