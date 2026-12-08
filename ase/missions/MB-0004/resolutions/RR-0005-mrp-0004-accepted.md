---
id: RR-0005
title: Accept MRP-0004 — drop net8.0 from ReadModel and upgrade held-back packages
status: active
risk_tier: high
triggered_by:
  - MRP-0004
mission: MB-0004@2
decided_by: Tim Genge (repo owner)
approved_by: Tim Genge (repo owner)
decided: 2026-12-08
supersedes: none
superseded_by: none
---

# RR-0005: Accept MRP-0004 — drop net8.0 from ReadModel and upgrade held-back packages

## 1. Decision outcome [core]

- **Decision:** Accept the MB-0004 delivery — `CascadeEsdm.ReadModel` ships `net10.0` only and the MB-0003 net8.0-held packages are upgraded to latest stable.
- **Approved option:** accept (merge-ready)
- **Scope of approval:** Covers merging PR #41 (`mb-0004-drop-net8-upgrade-packages` → `develop`) as delivered: TFM removal, `Microsoft.Extensions.*` 10.0.16→11.0.1, `System.Text.Json` 10.0.16→11.0.1, `AutoMapper` 16.3.0→17.0.0, and the accompanying governance doc updates (MP-cascade-core@3, WR-cascade-dotnet@3). Does NOT cover package publishing, version bumps of shipped packages, or the deferred majors (System.CommandLine 3.x, NSubstitute, FluentAssertions).

## 2. Rationale and trade-offs [core]

- **Why chosen:** All 9 ACs verified — zero code changes required by any upgrade, 559/559 tests green including Docker functional tests, pack pipeline green with ReadModel nupkg `net10.0`-only, zero NU* warnings and a clean vulnerability scan. The net8.0 asset removal was pre-approved as a deliberate breaking change at brief drafting.
- **Key trade-offs accepted:** .NET 8 consumers lose the ReadModel package asset (must retarget to .NET 10); dependency graph moves to the .NET 11 package lines; AutoMapper moves to the dual-licensed 17.x line.
- **Rejected and why:** holding packages at 10.x/16.3.0 — unnecessary, since nuspec verification confirmed netstandard2.0/2.1 assets for every required consumer TFM.

## 3. Constraints and follow-on rules [core]

- MUST: communicate the net8.0 asset removal in release notes for the next `CascadeEsdm.ReadModel` publish.
- MUST: obtain a Community/commercial AutoMapper license key before production deploy (pre-existing RR-0003 follow-up; enforcement is log-only).
- SHOULD: revisit deferred majors (System.CommandLine 3.x, NSubstitute, FluentAssertions) in a future mission when their blockers clear.
- **Operational limits:** none new — no workflow, packaging-metadata, or TFM changes beyond the approved scope.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner — merge-readiness reviewer | high | 2026-12-08 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** MRP-0004 (`ase/missions/MB-0004/merge-readiness/MRP-0004-drop-net8-upgrade-held-packages.md`)
- **Evidence relied on:** MRP-0004 §1 scope-to-proof map and §2 verification bundle — C-1 build (24 warnings, 0 NU*), C-2 559/559 tests, C-3/C-4 pack pipeline, nupkg `lib/net10.0/` only, clean vulnerability scan; nuget.org nuspec TFM evidence for all bumped packages.
- **Tool outputs:** `/tmp/mb0004-build.log`, `/tmp/mb0004-test.log`, `/tmp/mb0004-buildlocal.log`; PR https://github.com/tsgenge/cascade/pull/41

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — no reusable lesson beyond existing rules; the "verify nuspec TFM assets before bumping" practice is already captured in MB-0004 brief §5 guidance | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — C-1..C-4 performed as designed; no new gate needed | none |
| Workflow Runbook (mission delta) | none — no mission runbook exists | none |
| Mission Brief (active / template) | none — acceptance confirms the approved scope; no brief change required | none |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** Closes MB-0004 review. On merge, mission pack MP-MB-0004 → `status: closed` and this record links from the MRP.
