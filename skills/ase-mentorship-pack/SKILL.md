---
name: ase-mentorship-pack
description: Create, maintain, and propose updates to Mentorship Packs — reusable human-approved rulebooks that scope agent behavior across the system, a domain, a folder, or a change class, plus the focused mission pack derived from them for one Mission Brief. Use when setting up team norms for agents, codifying how an area is worked, converting AGENTS.md or rules files into packs, drafting a Mission Brief, or proposing a rule after a human corrects agent work.
---

# Mentorship Pack

Two kinds of pack:

| Kind | Template | Location | Authored by | Holds |
|---|---|---|---|---|
| Source pack | [template.md](references/template.md) | `<mentorshipPackPath>/MP-<slug>.md` (default `docs/constitution/`) | Human (agent drafts and proposes) | Canonical rules |
| Mission pack | [mission-template.md](references/mission-template.md) | `<missionsPath>/MB-NNNN/mentorship/MP-MB-NNNN.md` | Agent, derived from source packs | Verbatim excerpts with references, nothing original |

Agents executing a mission load the mission pack, not the source packs. Source packs are where rules change.

**Repo options.** On first invoke in a repo, read this skill's own `references/options.json`. If `mentorshipPackPath` or `missionsPath` is unset (`null`), invoke `ase-set-options` to prompt the human and write the values before proceeding; if `ase-set-options` is not installed locally, fetch `skills/ase-set-options/` from `https://github.com/tsgenge/ase` into this repo's `skills/` folder first. Use `mentorshipPackPath` wherever this skill says `docs/constitution` (default `docs/constitution`) and `missionsPath` wherever it says `ase/missions` (default `ase/missions`). Also read `commitAfterAseAction` from the same file: when `true`, commit each completed action (pack drafted, approved, updated, or refreshed) with a message naming the artifact; when `false` or unset, leave changes uncommitted.

## Source pack scopes

| `scope` | `applies_to` | Use for |
|---|---|---|
| `cross-cutting` | `all` | How we build here: system map, global invariants, governance, secrets, risk tiers |
| `domain` | domain names | A business or technical domain that spans folders (billing, search, auth) |
| `folder` | path globs | A module, service, or directory (`db/migrations/**`, `src/catalog/**`) |
| `change-class` | change kinds | A kind of change wherever it lands (schema migration, dependency upgrade, hotfix) |

A repo needs exactly one active `cross-cutting` pack. Add narrower packs when a cross-cutting pack grows past what a mission should load, or when an area has its own owners or rules. Narrower packs set `parent:` to the pack they narrow.

## Roles

- Humans author and approve source packs.
- Agents draft source packs and propose updates. Agents never apply an update to a source pack without approval.
- Agents form mission packs. A mission pack is approved together with its Mission Brief.

## Create a source pack

1. **Pick the scope.** If the content only matters when a given path, domain, or change kind is in play, it belongs in a narrower pack, not the cross-cutting one.
2. **Mine existing sources:** `AGENTS.md`, `CLAUDE.md`, `.cursor/rules/` (including path-scoped rules, which map to `folder` packs), `README`, `CONTRIBUTING`, CI config, lint config, `CODEOWNERS`, recent PR review comments, past incident notes.
3. **Draft** into the six sections of the template. Narrower packs describe only their own area and do not restate parent content. Cite each source in a comment so the human can verify it.
4. **Write `applies_to` and `summary`.** They must be enough to decide relevance without reading the body.
5. **Tag and number** every rule: `[invariant]` (must hold) or `[preference]` (guides trade-offs), and an ID `R-n` unique within the pack.
6. **Map** each `[invariant]` that is essential to a Workflow Runbook gate, check, or trigger in the `Enforced via` column. If no gate exists yet, write `none: propose WR gate`.
7. **Human review.** Do not set `status: active` until the human names this pack and tells you to activate it. If the message could be a comment, a content edit, or an approval, ask which. Then set `status: active` and `version: 1`.

On human-approved deprecation or retirement, record the date, reason and successor in the changelog. Activate the successor to a cross-cutting pack in the same change to maintain exactly one active pack. Re-evaluate affected active mission selections before resuming. If required coverage is missing, hold the affected path and ask the owner.

## Authoring rules

- Encode outcomes, quality criteria, preferences, and boundaries.
- Do not encode step-by-step thinking procedures ("how to debug", "how to design").
- Keep one rule per line, short, and checkable where possible. A rule must make sense when excerpted alone, because mission packs copy rules out of context.
- Use pointers over copies. Link to docs, examples, and APIs.
- Rule IDs are stable. Reword a rule under the same ID only if its meaning holds; otherwise retire the ID and add a new one.
- A narrower pack may add rules or tighten them. It may relax a parent `[invariant]` only when a Resolution Record says so.
- If the harness loads `AGENTS.md` or rules files, keep the packs canonical and reference them from those files rather than duplicating them.

## Form a mission pack

Run this while drafting a Mission Brief, once its section 4 Touch set is known. The goal is the smallest pack that carries every rule that can bind this mission.

```
- [ ] 1. Select source packs from frontmatter
- [ ] 2. Excerpt
- [ ] 3. Account for exclusions
- [ ] 4. Size check
- [ ] 5. Link and approve with the brief
```

1. **Select from frontmatter.** Read only the frontmatter of each pack in `<mentorshipPackPath>` (see "Repo paths") with `status: active`. Include:
   - the `cross-cutting` pack, always;
   - each `folder` pack whose `applies_to` globs match a path in the touch set;
   - each `domain` pack whose domain the brief names or whose area the touch set enters;
   - each `change-class` pack whose change kind the conceptual plan includes or may include;
   - the `parent:` chain of every included pack.
   List every pack you considered in `sources`, at the version you read, including ones you then excluded.
2. **Excerpt.** Read the bodies of included packs only. Copy what binds this mission into the matching section of the mission template, verbatim, with a reference after each item (`MP-<slug>@<v>#R-n` for rules, `MP-<slug>@<v>§n` for other content). Always carry:
   - every `[invariant]` from each included pack, unless it cannot apply to this touch set;
   - every item the source pack's "Mission pack carry-over" lists;
   - from the cross-cutting pack: owners for the touched areas, risk tiers, consult protocol, Resolution Record authorship policy, secrets handling, and contradiction handling.
   Include a `[preference]` only when it bears on a trade-off this mission is likely to face. Never paraphrase, merge, or reword a rule. Never add a rule that is not in a source pack; mission-specific constraints belong in the Mission Brief.
3. **Account for exclusions.** In Excluded, list every considered pack you left out and every `[invariant]` from an included pack you left out, each with a reason. In Load on demand, list source sections the mission may need if it goes a certain way, with the condition.
4. **Size check.** Meet the context budget in the cross-cutting pack. If none is set, aim for a mission pack a reader can scan in about five minutes. If the pack is still too large, the mission is probably too broad; say so to the human rather than dropping invariants.
5. **Link and approve.** Set `mentorship:` in the brief's frontmatter to the mission pack path, and list its `sources` in `mentorship_packs`. The human approves the selection when they approve the brief: show the included packs, the excluded invariants, and the load-on-demand conditions in the approval summary. Set the mission pack `status: active` when the brief is approved.

## Keep a mission pack current

- **Source pack updated during the mission** (approved bump to a listed source): re-excerpt the affected items, update `sources`, bump `version`, add a refresh log row, and note the change in the Continuity Pack. If the update adds or tightens an `[invariant]`, it applies from that point. For a relaxation, keep the earlier invariant and its versioned citation in force until the human acknowledges the change for this mission. Record the pending exception and subsequent acknowledgement (actor, date and source) in the refresh log and CP. Sync the brief’s source references on refresh.
- **Touch set grows:** re-run selection for the new paths, domains, or change classes. Load the needed source sections, add them to the mission pack, bump `version`, and log it. If the growth breaches the brief's envelope, raise a Consultation Request Pack first.
- **Entry gate and resume:** compare each source version and status against the current source packs. Re-run selection if a source is missing, deprecated or retired. Refresh before continuing.
- **Never** edit a rule in a mission pack to change what it says, or drop an invariant to save space without listing it under Excluded.
- When the mission is `done` or `superseded`, set the mission pack `status: closed` and leave it as the record of what governed it. Do not refresh it after that.

## Proposing an update (inferred mentorship)

Trigger: a human corrects agent output, refactors it, or leaves a review comment that generalises. Updates always target a source pack. If the rule came from a mission pack, follow its reference to the source rule.

Propose this to the human; do not edit the pack yet:

```markdown
**Proposed Mentorship Pack update:** MP-<slug> (source pack)
- Observed correction: <what the human changed or said, with link>
- Target: <new rule | MP-<slug>@<v>#R-n | MP-<slug>@<v>§n>
- Proposed principle: <one general, plain-language rule>
- Pack placement: <why this scope: cross-cutting | domain | folder | change-class>
- Section: <Map | Engineering intent | Operating playbook | Context engineering rules | Governance and safety>
- Priority: [invariant] | [preference]
- Enforced via: <WR gate/check, or none>
- Example: <short before/after>
```

Place the rule in the narrowest pack where it holds. A lesson from one folder does not belong in the cross-cutting pack.

On approval: apply the edit only after the human names the source pack and accepts the proposed principle in words you can write down. If you would have to paraphrase, restate the principle and wait. Then assign the next `R-n` if it is a new rule, bump `version`, and add a changelog row. Link the Resolution Record if the change came from one. Then refresh any active mission pack that lists this source. Leave closed mission packs frozen as the record of the standards in force.

## Applying a pack (agent)

Load the mission pack named in the Mission Brief's `mentorship:` field before starting. Load source packs only for items under Load on demand, or when a mission pack reference needs its surrounding context. When two rules conflict, follow `[invariant]` over `[preference]` and the narrower source scope over the broader one. If a conflict is still unresolved, follow the contradiction handling rule, or raise a Consultation Request Pack.
