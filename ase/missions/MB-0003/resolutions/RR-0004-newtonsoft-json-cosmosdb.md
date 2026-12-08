---
id: RR-0004
title: Add explicit Newtonsoft.Json reference to CascadeEsdm.Storage.CosmosDb
status: active
risk_tier: medium
triggered_by:
  - CRP-0004
mission: MB-0003@1
decided_by: Tim Genge
approved_by: Tim Genge
decided: 2026-12-08
supersedes: none
superseded_by: none
---

# RR-0004: Add explicit Newtonsoft.Json reference to CascadeEsdm.Storage.CosmosDb

## 1. Decision outcome [core]

- **Decision:** Add `Newtonsoft.Json` 13.0.4 as an explicit `PackageReference` in `src/infrastructure/CascadeEsdm.Storage.CosmosDb/CascadeEsdm.Storage.CosmosDb.csproj`, conditional on confirmation that the Cosmos SDK still requires it — confirmed for 3.64.0 (the adopted latest stable): the `CheckNewtonsoftJsonPresence` build target exists and `DocumentClient..ctor` throws `FileNotFoundException` without the assembly.
- **Approved option:** CRP-0004 Option A, per human qualification "if confirmed still required for later versions of the Cosmos SDK" — confirmed: no stable Cosmos release newer than 3.64.0 exists, and 3.64.0 requires it.
- **Scope of approval:** Covers the single new external `PackageReference` (Newtonsoft.Json 13.0.4, MIT) in the CosmosDb project only. Does not cover adding Newtonsoft anywhere else or changing CosmosJsonNetSerializer (which is System.Text.Json-based).

## 2. Rationale and trade-offs [core]

- **Why chosen:** The Cosmos SDK has always required Newtonsoft.Json at runtime (identical check in 3.57.0 and 3.64.0); it was previously supplied accidentally via `Microsoft.TestPlatform.TestHost` ← `Microsoft.NET.Test.Sdk` 17.x. Declaring it on the shipped project fixes both the test suite and real NuGet consumers.
- **Key trade-offs accepted:** One new external dependency in the shipped nuspec; Newtonsoft.Json is a broad dependency surface.
- **Rejected and why:** Option B (test-only) leaves the latent consumer-facing failure; Option C (hold Test.Sdk at 17.x) relies on the same transitive accident and forgoes latest stable.

## 3. Constraints and follow-on rules [core]

- MUST: use `Newtonsoft.Json` 13.0.4 (latest stable, MIT, no known vulnerabilities).
- MUST: keep the reference scoped to `CascadeEsdm.Storage.CosmosDb` — no other project needs it.
- SHOULD: if a future Cosmos SDK release drops the Newtonsoft requirement, remove the reference.
- **Operational limits:** If Cosmos 3.64.0 shows further runtime issues in functional tests beyond the Newtonsoft failure, stop and reassess.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner / mission approver | medium | 2026-12-08 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0004
- **Evidence relied on:** 19/263 WriteModel.Tests functional failures (`FileNotFoundException: Newtonsoft.Json, Version=10.0.0.0` at `CosmosClient..ctor`); baseline `project.assets.json` showing `Newtonsoft.Json/13.0.1` via `Microsoft.TestPlatform.TestHost/17.8.0`; identical `CheckNewtonsoftJsonPresence` target in Cosmos 3.57.0 and 3.64.0 nupkgs; zero repo `.cs` usage of Newtonsoft.
- **Tool outputs:** `dotnet test` failure log; baseline-worktree restore comparison.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none | — |
| Workflow Runbook (repo, `docs/runbooks/`) | none | — |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0003: resolutions += RR-0004; §8 row; version bump; non-goal "no new external deps" annotated with approved exception | applied (MB-0003@2) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** The `AzureCosmosDisableNewtonsoftJsonCheck` bypass was tried and rejected — it silences the build check but not the runtime requirement.
