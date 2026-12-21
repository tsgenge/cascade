---
id: CRP-MB-0006-04
title: View-profile configuration cardinality
status: resolved
owner: Devin
target_role: Repo owner
risk_tier: medium
urgency: blocking
trigger: MB-0006 §7 must-escalate — behavior change beyond active RR-MB-0006-03; PR #44 review comment r4934039331
mission: MB-0006@3
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: RR-MB-0006-04
created: 2026-12-19
---

# CRP-MB-0006-04: View-profile configuration cardinality

## Decision statement

Should `UsingProjection` require exactly one concrete `ViewProfileConfiguration<TView>` per view, continue composing every discovered configuration deterministically, or introduce an explicit selection mechanism for multiple configuration types?

## Minimal context

- **Relevant brief excerpts:** MB-0006 §7 makes behavior or public-surface changes beyond active RR-MB-0006-03 a repo-owner decision. RR-MB-0006-03 currently requires *at least one* same-assembly configuration and collates only missing configurations.
- **Human feedback:** Tim Genge, PR #44 review comment r4934039331: “I think a view should only have 1 IViewProfileConfiguration, or its going to be random which one is injected into the view projector.”
- **Constraints:** do not redesign decorators or projection behavior outside the approved composition correction. Any cardinality change must fail during bootstrapping and be reflected in documentation and tests.
- **Impacted modules:** `ProjectionBuilder`, `RootViewProfile<TView>`, read-model composition tests, `docs/ReadModel.md`, `docs/CompositionUsage.md`, and AI-context examples.

## Options and trade-offs

### Option A: Require exactly one configuration per view

- **What:** keep the existing missing-configuration validation, add multiple-configuration validation, and collate both kinds of invalid views into bootstrapping exceptions. Register and build the single discovered configuration.
- **Pros:** unambiguous mental model; prevents duplicate or contradictory event mappings; matches the repo owner's expressed preference; simple consumer guidance (“each view has one profile configuration”).
- **Cons:** removes the ability to split mappings for one view across multiple configuration classes; consumers with split configurations must merge them; slightly more restrictive than the active RR.
- **Risk / cost / timeline:** medium-low risk and small implementation cost: localized validation, focused tests, and documentation updates. No runtime migration or persisted-data impact.
- **Blast radius:** composition for consumers that define more than one concrete configuration for the same view in the view assembly.
- **Rollback:** revert the multiple-configuration validation and restore current enumerable composition.

### Option B: Keep multiple configurations and document deterministic composition

- **What:** preserve the active RR's “at least one” behavior. `RootViewProfile<TView>` continues to receive `IEnumerable<IViewProfileConfiguration<TView>>` and build every discovered configuration; clarify ordering and duplicate-mapping responsibility in docs, and add tests proving multiple configurations are all applied deterministically.
- **Pros:** no new behavior restriction; supports splitting a large view's mappings across several focused configuration classes; no consumer migration.
- **Cons:** does not implement the owner's expressed preference; duplicate event mappings can conflict or make the effective projection hard to reason about; registration order is deterministic by type name but semantic precedence is still unclear.
- **Risk / cost / timeline:** low implementation cost but medium design risk because invalid or overlapping mapping definitions fail later or produce difficult-to-predict profiles.
- **Blast radius:** all views with multiple same-assembly configuration classes.
- **Rollback:** no rollback needed if retained; later tightening to Option A would be another behavior change.

### Option C: Allow multiple types but require explicit selection

- **What:** permit multiple configuration classes to exist but require the selected configuration type to be supplied in composition, for example through an `AddView` overload or fluent registration extension.
- **Pros:** explicit and unambiguous while preserving the ability to keep alternative or specialized configuration classes in the same assembly; avoids reflection cardinality rules.
- **Cons:** expands public API surface beyond the currently approved shape; adds repetitive bootstrapping noise for the common single-configuration case; does not fit the current “configuration in the same assembly is discovered” guidance without a larger docs redesign.
- **Risk / cost / timeline:** medium risk and medium cost because this is a deliberate public composition API change with broader docs/tests.
- **Blast radius:** public read-model composition API and all consumer bootstrapping examples.
- **Rollback:** remove the selection overload and restore discovery-only composition; consumers would delete explicit selections.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Owner review comment | PR feedback | Tim Genge asked for one configuration per view, citing uncertain injection behavior | PR #44 discussion r4934039331 |
| Current injection behavior | source inspection | `RootViewProfile<TView>` injects `IEnumerable<IViewProfileConfiguration<TView>>` and calls `Build` for every item, so one configuration is not randomly selected; all discovered configurations are composed | `src/read/CascadeEsdm.ReadModel/Projecting/Configuration/RootViewProfile.cs` lines 9-14 |
| Current discovery behavior | source inspection | `ProjectionBuilder` discovers every concrete same-assembly configuration, orders types deterministically by full name, and registers each closed configuration type | `src/read/CascadeEsdm.ReadModel/Composition/ProjectionBuilder.cs` lines 88-107 |
| Active decision constraint | governance artifact | RR-MB-0006-03 currently states “at least one concrete” configuration; changing that wording is a decision-bearing amendment rather than routine correction | `ase/missions/MB-0006/resolutions/RR-MB-0006-03-profile-configuration-resolution.md` |
| Focused composition verification | test run | `UsingProjection_WhenComposed_CanResolveDecoratedClosedProjectorPipeline` and `UsingProjection_WhenViewMissingConfiguration_ThrowsBootstrappingException` passed 2/2 on 2026-12-19; no test currently pins multiple-configuration cardinality | terminal command filtered `ProjectionBuilderTests`, exit 0 |

## Blast radius and rollback

- **What can break:** consumer bootstrapping if multiple same-assembly configurations exist; AutoMapper profile construction if duplicate event mappings are composed; documentation accuracy if cardinality remains ambiguous.
- **Who is affected:** package consumers using `UsingProjection`, especially consumers that split one view's mappings across multiple configuration classes.
- **Rollback plan:** all options are localized composition/test/docs changes. Revert the selected validation or selection mechanism; no persisted data, wire format, package version, or external service state is affected.

## Recommendation and question

- **Recommended:** Option A, because one configuration per view gives the simplest and least ambiguous projection contract, matches the owner's expressed design preference, and the feature is still inside the mission's unreleased composition replacement.
- **Question:** Approve Option A (exactly one configuration per view), Option B (retain deterministic multi-configuration composition), or Option C (explicit configuration selection)?

## Follow-up

- **Tim Genge, Repo owner, 2026-12-21T08:53, direct activation answer:** “Approve RR-MB-0006-04 and RR-MB-0006-05: activate them but do not implement. I'll implement under a new agent.” Response: RR-MB-0006-04 activated; no implementation was performed because the instruction limited this session to activation and stated implementation would occur under a new agent.

<!-- Per reply, record speaker, date, source, exact words, response and outstanding question. -->
