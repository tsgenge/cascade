---
id: CRP-MB-0006-05
title: Infrastructure ownership of view-container composition
status: resolved
owner: Devin
target_role: Repo owner
risk_tier: high
urgency: blocking
trigger: WR-cascade-dotnet T-2 / MB-0006 §7 — public composition API change beyond the approved surface; PR #44 review comment r4988777609
mission: MB-0006@3
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: RR-MB-0006-05
created: 2026-12-19
---

# CRP-MB-0006-05: Infrastructure ownership of view-container composition

## Decision statement

How should view persistence container selection be owned so read/write bootstrapping remains infrastructure-independent while Cosmos can require and differentiate its view container from the event-stream container?

## Minimal context

- **Relevant brief excerpts:** MB-0006 §4 says transport/storage construction belongs in infrastructure packages, read-side projection lives in `CascadeEsdm.ReadModel`, and infrastructure must not depend on read-model assemblies. MB-0006 §7 escalates public API changes beyond the approved surface.
- **Human feedback:** Tim Genge, PR #44 review comment r4988777609: “ContainerType feels like an infrastructure concern… Ideally, we need to ensure Write / Read bootstrap is infrastructure independent… What if we have an WithViewContainer … on the Cosmos bootstrapping. We'd need to check that the container is defined when it matters, check for how the EventStream container is referenced. We'd also need a way to tell the difference between the View and Event Stream containers (as they're both the same interface). Put together a CRP with some ideas.”
- **Owner iteration:** Tim Genge prefers Option B if it is simplified to marker-based container-type discovery: add the marker interface, narrow `ViewProjectionStore` to that marker, and have `ProjectionBuilder` use the single registered marker implementation type, throwing if zero or multiple registrations exist. This CRP update is for owner re-review and is not yet approval.
- **Constraints:** preserve the layering rule that infrastructure packages do not depend on read-model assemblies; avoid a redesign that makes SQL or non-document providers implement Cosmos-shaped concepts unnecessarily; assume one view container per endpoint only if that constraint is explicit and validated; keep the event-stream container distinct from the view container.
- **Impacted modules:** `ProjectionBuilder`/`UsingProjection`, `ViewProjectionStore`, shared storage abstractions, `CosmosStorageBuilder`, `CosmosDbContainer<>`, read-model composition tests, storage provider tests, docs, and AI-context examples.

## Options and trade-offs

### Option A: Keep container selection in read composition

- **What:** retain `AddView<TView, TContainer>()` and `AddView(Type viewType, Type containerType)`; treat `IDocumentContainerDefinition` as a storage-neutral metadata contract rather than a Cosmos-specific type; improve naming/docs but make no architectural change.
- **Pros:** smallest change; current tests and API remain stable; no shared storage abstraction refactor; consumers explicitly choose the container per view and can use more than one view container.
- **Cons:** read bootstrapping still exposes storage collection/container selection, which the repo owner identifies as an infrastructure concern; SQL-style providers inherit a document-container-shaped public contract; accidental wrong-container selection remains a consumer bootstrap error; does not satisfy the review feedback without a further decision.
- **Risk / cost / timeline:** low implementation cost but medium architectural risk because the undesirable coupling becomes public API and harder to remove after release.
- **Blast radius:** all consumers configuring projections; future storage providers inherit the shape.
- **Rollback:** none needed if retained; replacing it later is a breaking public API change.

### Option B: Cosmos-owned single view container discovered through marker registration

- **What:** introduce `IViewContainerDefinition : IDocumentContainerDefinition` parallel to `IEventStreamContainer`; add `CosmosStorageBuilder.WithViewContainer<TContainer>()`, which records/registers that container type as the single `IViewContainerDefinition` for the endpoint. Narrow `ViewProjectionStore<TView,TContainer>` to `where TContainer : IViewContainerDefinition`. Change read bootstrapping to `AddView<TView>()` without a container argument, with corresponding containerless non-generic and assembly-scanning forms. `ProjectionBuilder` inspects service registrations for `IViewContainerDefinition`, requires exactly one registered container implementation type, uses that type when closing/registering each view-specific `IViewProjectionStore<TView>` as `ViewProjectionStore<TView,TContainer>`, and throws a bootstrapping exception if no view-container type is registered or more than one is registered. The existing open-generic Cosmos `IPartitionedContainer<>` registration then supplies the correct partitioned container; no separate type-erased view-storage abstraction is required.
- **Pros:** read bootstrapping no longer names a container; Cosmos owns Cosmos container selection; the marker distinguishes view and event-stream containers; one-endpoint/one-view-container assumption is explicit and enforceable; the implementation is much smaller than the original type-erased-store variant because the existing `IPartitionedContainer<TContainer>` shape and Cosmos open-generic registration are retained; SQL/non-document providers are not forced to implement a new read-specific factory or store port.
- **Cons:** read composition still depends on the document-container abstraction family rather than becoming fully storage-shape-agnostic; inspecting service registrations for a marker implementation type is a relatively indirect composition mechanism; keyed/multiple infrastructure endpoints cannot be represented beyond the explicitly validated exactly-one registration rule; providers must register the view container in a way that exposes exactly one implementation type for discovery.
- **Risk / cost / timeline:** medium-low implementation cost and medium review risk because it changes public read/Cosmos bootstrapping and shared marker abstractions but avoids a broad storage refactor. No persisted-format migration is required; the same Cosmos container/documents can be used.
- **Blast radius:** read-model composition, Cosmos storage registration, all projection consumer bootstrapping examples, and future storage providers that support projections.
- **Rollback:** restore the generic-container `AddView` overloads and the wider `IDocumentContainerDefinition` constraint/registration path; because no released package contains MB-0006 yet, rollback is confined to this branch unless the API ships first.

### Option C: Provider-owned view persistence factory

- **What:** define a provider-neutral view persistence factory/port in shared abstractions, with infrastructure providers responsible for creating the correct low-level view store for each requested view. Cosmos registers its factory from `WithViewContainer<TContainer>()`; a SQL provider could create table-backed stores without any document-container concept. `UsingProjection` only registers views and delegates store construction to the provider port.
- **Pros:** cleanest infrastructure independence; provider-specific details stay entirely inside provider packages; supports future per-view containers, multiple storage technologies, or non-document stores without reshaping read bootstrapping.
- **Cons:** largest design and implementation cost; the current internal `IViewProjectionStore<TView>` cannot be implemented by infrastructure without either moving/exposing a read-specific contract or introducing a lower-level type-erased port; more abstraction is required before the exact contract is proven; broad refactor of projection tests and provider contracts.
- **Risk / cost / timeline:** high design cost and medium-high implementation risk; likely requires a dedicated follow-up mission unless scoped very carefully.
- **Blast radius:** shared kernel abstractions, every storage provider, read-model composition/projection internals, docs, and consumer bootstrapping.
- **Rollback:** revert the new factory/port and restore the current internal store registration. Rollback is code-only but broad once providers implement the port.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Owner review comment | PR feedback | Repo owner asked for infrastructure-independent read/write bootstrap, a possible Cosmos `WithViewContainer`, validation when needed, differentiation from event-stream containers, and a CRP | PR #44 discussion r4988777609 |
| Owner design iteration | session feedback | Repo owner prefers Option B if simplified to marker registration plus `ViewProjectionStore` constraint narrowing and exactly-one registered container-type discovery; requested this CRP update before re-review | Tim Genge, 2026-12-21 session message quoted in Follow-up |
| Current read coupling | source inspection | `ProjectionBuilder.AddView<TView,TContainer>()` requires every view registration to name an `IDocumentContainerDefinition`, and the non-generic overload takes a container `Type` | `src/read/CascadeEsdm.ReadModel/Composition/ProjectionBuilder.cs` lines 23-45 |
| Current projection-store coupling | source inspection | `ViewProjectionStore<TView,TContainer>` depends on `IPartitionedContainer<TContainer>`; the container type is embedded in the read-model store implementation | `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs` lines 25-40 |
| Phantom generic evidence | source inspection | `IPartitionedContainer<TCollection>` does not use `TCollection` in any method signature; the generic currently acts only as a compile-time container discriminator | `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/IPartitionedContainer.cs` lines 1-12 |
| Cosmos behavior | source inspection | `CosmosDbContainer<TContainer>` creates `TContainer` itself and uses its `Name` to select the Cosmos container; `CosmosStorageBuilder` separately requires only `WithEventStreamContainer` and registers open generic `IPartitionedContainer<>`/`IPagedContainer<>` implementations | `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CosmosContainer.cs` lines 19-25 and 108-111; `CosmosStorageBuilder.cs` lines 21-27 and 47-71 |
| Existing marker pattern | source inspection | `IEventStreamContainer` is already a marker over `IDocumentContainerDefinition`; there is no corresponding view-container marker | `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/IEventStreamContainer.cs` lines 1-6 |
| Dependency direction | command output | `dotnet list` shows Cosmos storage references only SharedKernel, while ReadModel references SharedKernel and ReadModel.Abstractions; neither currently depends on the other, so a provider factory cannot directly implement the read model's internal store contract without moving abstraction ownership | terminal, 2026-12-19 |
| Current behavior verification | test run | Focused `ProjectionBuilderTests` for view/store registration, assembly scanning, and decorated projector resolution passed 3/3 on 2026-12-19 | terminal command filtered `ProjectionBuilderTests`, exit 0 |

## Blast radius and rollback

- **What can break:** projection composition for every consumer, Cosmos container selection, event-stream container isolation, storage-provider implementer contracts, and documentation/examples.
- **Who is affected:** all package consumers configuring read-model projections and all current/future storage providers. Because MB-0006 is not merged or released, current external consumer migration impact is expected to be low, but the API decision becomes expensive once shipped.
- **Rollback plan:** no option requires persisted-data migration. Roll back by restoring the current `AddView<TView,TContainer>` registration shape and internal `ViewProjectionStore<TView,TContainer>` dependency. The broader Option C may require coordinated rollback across shared abstractions and providers if implementation begins.

## Recommendation and question

- **Recommended:** Option B as revised, because it directly satisfies the owner's suggested Cosmos `WithViewContainer` direction and makes read bootstrapping infrastructure-independent while retaining the existing partitioned-container implementation shape and avoiding the broader abstraction churn of Option C. Option C remains architecturally cleaner if multiple provider-specific persistence models are expected soon, but it is broad enough that it may warrant a separate mission.
- **Question:** Does revised Option B now accurately capture the preferred design? Approve Option A (retain read-side container selection), revised Option B (Cosmos-owned single view container discovered through exactly-one marker registration), or Option C (provider-owned view persistence factory)?

## Follow-up

- **Tim Genge, Repo owner, 2026-12-21, session message:** “CRP-MB-0006-05 : I prefer option B, but once we've added the marker interface all we need to do is change ViewProjectionStore implementation to "where TContainer : IViewContainerDefinition", and change bootstrapping (ProjectionBuilder) of the view specific IViewProjectorStore to use the registered type of that interface - and to throw an exception if its not yet registered or there are more than 1 registered. Update the CRP Option B (if you don't mind). Once updated I'll re-review”
- **Agent response, 2026-12-21:** Option B revised from the original type-erased view-storage proposal to the simpler marker-registration design described by the repo owner. The revision explicitly retains the existing `IPartitionedContainer<TContainer>` shape, uses exactly-one `IViewContainerDefinition` registration discovery in `ProjectionBuilder`, and requires a bootstrapping exception for zero or multiple registrations.
- **Tim Genge, Repo owner, 2026-12-21, interrupted session message:** “CRP-MB-0006-05. I select option A” — immediately corrected before any agent action.
- **Tim Genge, Repo owner, 2026-12-21, corrective session message:** “CRP-MB-0006-05, I select option B, sorry NOT option A, doh”
- **Agent response, 2026-12-21:** the corrected Option B selection is treated as the sole owner decision. Draft RR-MB-0006-05 was created for high-risk record review/signoff; activation remained pending until the follow-up below.
- **Tim Genge, Repo owner, 2026-12-21T08:53, direct activation answer:** “Approve RR-MB-0006-04 and RR-MB-0006-05: activate them but do not implement. I'll implement under a new agent.” Response: RR-MB-0006-05 activated; no implementation was performed because the instruction limited this session to activation and stated implementation would occur under a new agent.
