---
id: MP-<slug>
title: <team / domain / folder / change class>
scope: cross-cutting     # cross-cutting | domain | folder | change-class
applies_to: all          # cross-cutting: all | domain: [<domain names>] | folder: [<path globs>] | change-class: [<change kinds>]
summary: <one line used to select this pack without reading its body>
parent: none             # MP ID this pack narrows, or none
version: 1
status: draft            # draft | active | deprecated | retired
owner: <human>
---

# MP-<slug>: <title>

Rules are tagged `[invariant]` (must hold) or `[preference]` (guides trade-offs). Every rule has an ID (`R-n`) that is stable across versions; never reuse a retired ID. Cite a rule as `MP-<slug>@<version>#R-n` and a section as `MP-<slug>@<version>§n`.

## 1. Map [core]

<!-- Domain and folder packs: describe only their own area. Leave system-wide content to the cross-cutting pack. -->

- **System overview:**
- **Domain notes:**
- **Architecture map / key modules and boundaries:**
- **UI surfaces:**
- **Tech stack:**
- **Agent role here:** <!-- what AI teammates are expected to do in this codebase -->

## 2. Engineering intent [core]

- **Goals:**
- **Non-functional priorities** (ordered):
- **Design rationale pointers:**
- **De-scoped areas:**
- **Do-not-touch boundaries:**

| ID | Rule | Priority | Enforced via |
|---|---|---|---|
| R-1 | | [invariant|preference] | WR-<slug> T-# / check / none |

## 3. Operating playbook [core]

- **Setup:**
- **Build and run:**
- **Testing expectations:**
- **Debugging practices:** <!-- tools and access, not thinking procedures -->
- **CI and release flow:**
- **Conventions:**
- **Patterns and examples:** <!-- links -->

## 4. Context engineering rules [extend]

- **Context budget:** <!-- what to load by default, what to load on demand; size target for a mission pack -->
- **Mission pack carry-over:** <!-- which sections and rules every mission pack must include from this pack, regardless of touch set -->
- **Priority semantics:** invariant over preference; narrower scope over broader scope.
- **Retrieval rules:** <!-- where truth lives; what to search first -->
- **Quarantine policy:** <!-- sources not to trust or load (stale docs, generated files) -->
- **Compaction visibility rules:** <!-- what must survive compaction -->
- **Contradiction handling:** <!-- what to do on conflict; when to raise a Consultation Request Pack -->

## 5. Governance and safety [core]

<!-- Cross-cutting packs own this section. Narrower packs add area owners and tighten; they do not restate. -->

- **Owners** (area → owner/role):
- **Approval thresholds / risk tiers:**
- **Consult protocol:** <!-- target roles, urgency levels, where CRPs go -->
- **Resolution Record authorship policy:** <!-- which tiers need named human approval -->
- **Secrets handling:**
- **Risky operations:**
- **Required evidence for sensitive changes:**

## 6. Lifecycle and references [extend]

- **Precedence:** <!-- org < cross-cutting < domain < folder < change-class, or as defined -->
- **Deprecations:**
- **Retirement rules:**
- **References:** <!-- APIs, runbooks, examples -->

## Changelog

| Version | Date | Change | Source (RR / review link) | Approved by |
|---|---|---|---|---|
| 1 | | Initial | | |
