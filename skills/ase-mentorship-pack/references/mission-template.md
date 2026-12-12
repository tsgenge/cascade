---
id: MP-MB-0000
title: <mission title> — focused mentorship
scope: mission
mission: MB-0000
version: 1               # bumped on every refresh or selection change
status: draft            # draft | active | closed (approved with the Mission Brief; closed on completion or supersession)
sources:                 # every source pack read during selection, at the version excerpted
  - MP-<slug>@<version>
selection_basis:         # what the selection was matched against
  touch_set:
    files_modules: [<paths or globs from Mission Brief §4 touch set>]
    domains: [<domains>]
    change_classes: [<change kinds>]
generated: <YYYY-MM-DD>
---

# MP-MB-0000: <mission title> — focused mentorship

Derived pack. Do not edit a rule here to change it. Propose the change against the cited source rule (`ase-mentorship-pack`, "Proposing an update"), then refresh this pack. Text under each source reference is copied verbatim from that source version.

Rules are tagged `[invariant]` (must hold) or `[preference]` (guides trade-offs). Priority: invariant over preference; narrower source scope over broader.

## 1. Map (excerpt)

<!-- Only the parts of each source Map that cover the touch set. -->

- <excerpt> — `MP-<slug>@<v>§1`

## 2. Rules in force

| Ref | Rule | Priority | Enforced via |
|---|---|---|---|
| MP-<slug>@<v>#R-n | <verbatim> | [invariant] | <verbatim> |

## 3. Operating playbook (excerpt)

- <excerpt> — `MP-<slug>@<v>§3`

## 4. Governance and safety (excerpt)

<!-- Always carried from the cross-cutting pack: owners for the touch set, risk tiers, consult protocol, RR authorship policy, secrets handling. -->

- <excerpt> — `MP-<slug>@<v>§5`

## 5. Context rules for this mission

- **Retrieval and quarantine:** <excerpt> — `MP-<slug>@<v>§4`
- **Contradiction handling:** <excerpt> — `MP-<slug>@<v>§4`

## 6. Load on demand

<!-- Source sections deliberately left out but likely to be needed if the mission goes a certain way. -->

| When | Load |
|---|---|
| <condition, e.g. touch set grows into db/migrations/> | `MP-<slug>@<v>§n` or `#R-n` |

## 7. Excluded

<!-- Every source pack that was considered and every invariant from an included pack that was left out, with a reason. Preferences may be excluded without listing. -->

| Source | Excluded | Reason |
|---|---|---|
| MP-<slug>@<v> | whole pack / #R-n / §n | <applies_to does not intersect touch set / not relevant because ...> |

## Refresh log

| Version | Date | Change | Trigger |
|---|---|---|---|
| 1 | | Initial selection | Mission Brief drafting |
