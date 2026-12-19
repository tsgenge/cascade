---
id: CRP-MB-0006-05
title: Infrastructure ownership of view-container composition
status: open
owner: Devin
target_role: Repo owner
risk_tier: high
urgency: blocking
trigger: WR-cascade-dotnet T-2 / MB-0006 §7 — public composition API change beyond the approved surface; PR #44 review comment r4988777609
mission: MB-0006@3
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: none
created: 2026-12-19
---

# CRP-MB-0006-05: Infrastructure ownership of view-container composition

## Decision statement

How should view persistence container selection be owned so read/write bootstrapping remains infrastructure-independent while Cosmos can require and differentiate its view container from the event-stream container?

## Minimal context

- **Relevant brief excerpts:** MB-0006 §4 says transport/storage construction belongs in infrastructure packages, read-side projection lives in `CascadeEsdm.ReadModel`, and infrastructure must not depend on read-model assemblies. MB-0006 §7 escalates public API changes beyond the approved surface.
- **Human feedback:** Tim Genge, PR #44 review comment r4988777609: “ContainerType feels like an infrastructure concern… Ideally, we need to ensure Write / Read bootstrap is infrastructure independent… What if we have an WithViewContainer … on the Cosmos bootstrapping. We'd need to check that the container is defined when it matters, check for how the EventStream container is referenced. We'd also need a way to tell the difference between the View and Event Stream containers (as they're both the same interface). Put together a CRP with some ideas.”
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

### Option B: Cosmos-owned single view container with type-erased view storage

- **What:** introduce a view-container marker (for example `IViewContainerDefinition : IDocumentContainerDefinition`) parallel to `IEventStreamContainer`; add `CosmosStorageBuilder.WithViewContainer<TContainer>()`; register a type-erased view storage abstraction (for example a non-generic `IViewDocumentStore` or non-generic partitioned-container abstraction) that `ViewProjectionStore<TView>` consumes. Cosmos implements that abstraction using the configured `TContainer`; `UsingProjection` changes to `AddView<TView>()` and validates at composition/startup that exactly one view-storage binding exists when views are registered.
- **Pros:** read bootstrapping no longer names a container; Cosmos owns Cosmos container selection; the marker distinguishes view and event-stream containers; one-endpoint/one-view-container assumption is explicit and enforceable; SQL providers can implement the type-erased view-store abstraction without exposing container selection in read composition.
- **Cons:** requires a new shared storage abstraction or adapter plus a moderate `ViewProjectionStore` refactor; duplicate infrastructure endpoints and keyed/named view stores need careful validation; existing `IPartitionedContainer<TCollection>` remains for write-side use, so two related shapes coexist unless migration is broadened.
- **Risk / cost / timeline:** medium implementation cost and medium-high review risk because it changes the public composition API and shared storage abstractions. No persisted-format migration is required; the same Cosmos container/documents can be used.
- **Blast radius:** read-model composition, Cosmos storage registration, all projection consumer bootstrapping examples, and future storage provider implementers.
- **Rollback:** restore the generic-container `AddView` overloads and `ViewProjectionStore<TView,TContainer>` constructor dependency; because no released package contains MB-0006 yet, rollback is confined to this branch unless the API ships first.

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

- **Recommended:** Option B, because it directly satisfies the owner's suggested Cosmos `WithViewContainer` direction and makes read bootstrapping infrastructure-independent with much less abstraction churn than Option C. Option C is architecturally cleaner if multiple provider-specific persistence models are expected soon, but it is broad enough that it may warrant a separate mission.
- **Question:** Approve Option A (retain read-side container selection), Option B (Cosmos-owned single view container plus type-erased view storage), or Option C (provider-owned view persistence factory)?

## Follow-up

<!-- Per reply, record speaker, date, source, exact words, response and outstanding question. -->
