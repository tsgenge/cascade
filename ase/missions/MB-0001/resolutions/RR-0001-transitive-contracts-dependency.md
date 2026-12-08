---
id: RR-0001
title: Transitive CascadeEsdm.Contracts flow accepted; declared only at SharedKernel.Abstractions
status: draft            # awaiting Tim Genge sign-off (high tier)
risk_tier: high
triggered_by:
  - CRP-0001
mission: MB-0001@1
decided_by: Tim Genge
decided: 2026-12-08
supersedes: none
superseded_by: none
---

# RR-0001: Transitive CascadeEsdm.Contracts flow accepted

## 1. Decision outcome [core]

- **Decision:** Downstream packages rely on transitive flow for `CascadeEsdm.Contracts`; it is declared explicitly only by `CascadeEsdm.SharedKernel.Abstractions`.
- **Approved option:** Option B (CRP-0001)
- **Scope of approval:** Dependency-declaration convention for `CascadeEsdm.Contracts` within this repo and its packages. Does not change package contents, APIs, or the Contracts assembly itself.

## 2. Rationale and trade-offs [core]

- **Why chosen:** Matches the repo's existing convention — implementation packages already consume `SharedKernel.Abstractions` types transitively without declaring them. Requiring explicit references for every touched assembly would turn the dependency graph into a fully-connected nest tree and add bookkeeping noise without a concrete failure to prevent.
- **Key trade-offs accepted:** nuspec metadata shows only the immediate dependency edge; if `SharedKernel.Abstractions` ever drops its Contracts reference, downstream compiles fail loudly at restore/build time — an acceptable, detectable failure mode.
- **Rejected and why:** Option A (explicit references everywhere) rejected as over-declaration inconsistent with repo convention; the user judged it would make the graph "a mess" and is not worth setting as a standard.

## 3. Constraints and follow-on rules [core]

- MUST: `CascadeEsdm.Contracts` carries zero in-repo project references (unchanged MB-0001 constraint).
- MUST: `CascadeEsdm.SharedKernel.Abstractions` is the only package that declares an explicit reference to `CascadeEsdm.Contracts`.
- SHOULD: New packages needing Contracts types SHOULD reference the immediate layer package they build on and let Contracts flow transitively; do not add explicit Contracts references without a documented reason.
- SHOULD: If a concrete transitive-flow failure occurs, prefer fixing the intermediate package's dependency declaration over sprinkling explicit references.
- **Operational limits:** Applies to project and package reference modes (`UseProjectReferences` true/false) equally; verified in both.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Mission owner / approver | high | 2026-12-08 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0001
- **Evidence relied on:** `dotnet build` slnx green; `dotnet test` 518/518; `build-local.ps1` package-refs mode green with nuspec inspection confirming the graph (see CRP-0001 evidence bundle).
- **Tool outputs:** nuspec `<dependency>` listings for Contracts, SharedKernel.Abstractions, WriteModel.Abstractions, ReadModel.Abstractions.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | Proposed new rule for `MP-cascade-core`: "Downstream packages consume `CascadeEsdm.Contracts` transitively via `CascadeEsdm.SharedKernel.Abstractions`; explicit Contracts references are not required and SHOULD NOT be added without cause." | proposed |
| Workflow Runbook (repo, `docs/runbooks/`) | Proposed C-check note in `WR-cascade-dotnet`: pack-order verification should assert Contracts is depended on only by SharedKernel.Abstractions. | proposed |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0001 bumped to v2: added constraint bullet and section 8 row referencing this record. | applied (MB-0001@2) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** Authored retroactively — the decision was made by the human during post-S-3 review on 2026-12-08 before this pack existed; recorded per `ase-resolution-record` close-the-loop workflow. Status remains `draft` pending Tim Genge's review/sign-off per high-tier authorship rules.
