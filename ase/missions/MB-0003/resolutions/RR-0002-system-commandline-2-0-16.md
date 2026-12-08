---
id: RR-0002
title: System.CommandLine upgrade to 2.0.16 with Program.cs port
status: active
risk_tier: medium
triggered_by:
  - CRP-0002
mission: MB-0003@1
decided_by: Tim Genge
approved_by: Tim Genge
decided: 2026-12-08
supersedes: none
superseded_by: none
---

# RR-0002: System.CommandLine upgrade to 2.0.16 with Program.cs port

## 1. Decision outcome [core]

- **Decision:** Upgrade `System.CommandLine` from `2.0.0-beta4.22272.1` to `2.0.16` (latest 2.x stable) and port `src/tools/CascadeEsdm.EventExtractor/Program.cs` to the stable API.
- **Approved option:** CRP-0002 Option B.
- **Scope of approval:** Covers the `Program.cs` CLI-parsing rewrite required by the upgrade; argument names/contract (`--source-root`, `--output-dir`, `--root-namespace`, `--assembly-name`, `--overwrite`) MUST remain identical. Does not cover upgrading to 3.x or any other package.

## 2. Rationale and trade-offs [core]

- **Why chosen:** Removes the 2022 beta pin with the smallest stable jump; satisfies the spirit of latest-stable while avoiding the larger 3.0 API generation.
- **Key trade-offs accepted:** Not the absolute latest stable (3.0.1 exists) — recorded as a deliberate major-version deferral; code change confined to one file.
- **Rejected and why:** Option A (3.0.1) — larger API jump than needed; Option C (keep beta) — leaves prerelease shipped and fails AC-1's intent.

## 3. Constraints and follow-on rules [core]

- MUST: preserve the CLI argument surface exactly; keep `EventExtractor.Tests` green without modifying test intent.
- SHOULD: prefer the smallest API port that compiles and behaves identically.
- **Operational limits:** If the 2.0.16 port reveals the API is incompatible in a way that effectively requires the 3.x surface, stop and return to CRP-0002 rather than silently retargeting.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner / mission approver | medium | 2026-12-08 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0002
- **Evidence relied on:** nuget.org flat container (2.0.7–2.0.16, 3.0.x stable); Program.cs single-file CLI surface; EventExtractor.Tests do not cover CLI parsing.
- **Tool outputs:** `dotnet build` compile errors during port (see Continuity Pack).

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none | — |
| Workflow Runbook (repo, `docs/runbooks/`) | none | — |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0003: resolutions += RR-0002; §8 row; version bump | applied (MB-0003@2) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** 3.0.1 deferral recorded; revisit if a future mission wants latest-major alignment.
