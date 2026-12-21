---
id: WR-cascade-dotnet
title: Cascade .NET repo workflow
version: 4
status: active
owner: Tim Genge
applies_to: all changes in this repository
mission: none
parent: none
risk_tiers:
  low: Internal refactor or additive change with no public API, package, or persisted-format impact
  medium: Public API addition, internal breaking change contained to this repo, or new test coverage for existing behavior
  high: Breaking change to shipped package surface or namespaces, persisted/wire format change, new external dependency, or security-relevant change
---

# WR-cascade-dotnet: Cascade .NET repo workflow

## 1. Entry gate [core]

- [ ] Mission Brief approved (`status: approved|active`)
- [ ] Mission mentorship pack loaded, and its `sources` versions match the current source packs (refresh if not)
- [ ] Resolution Records listed on the brief loaded
- [ ] Continuity Pack read (if resuming)
- [ ] Environment ready: `dotnet --version` (repo targets `netstandard2.1;net10.0` per `Directory.Build.props`; `CascadeEsdm.ReadModel` is `net10.0`-only)
- [ ] Baseline checks green: `dotnet build` and `dotnet test` on a clean checkout

## 2. Stages and gates [core]

| Stage | Checkpoint | Gate type | Stop rule | Required outputs |
|---|---|---|---|---|
| S-1 Understand | Touch set and dependency closure mapped; approach chosen | agentic | No path forward without a consult trigger firing | Notes in Continuity Pack |
| S-2 Implement | Changes made inside the brief's autonomy envelope | agentic | Any T-n trigger fires | Continuity Pack at reset points |
| S-3 Verify | C-1 through C-3 green for touched scope | deterministic | Any check fails after reasonable fix attempts | Check output referenced in Continuity Pack |
| S-4 Deliver | Merge-Readiness Pack produced | agentic + human | Human approves merge | Merge-Readiness Pack |

## 3. Deterministic checks [core]

| ID | Check | Command | Required at stage |
|---|---|---|---|
| C-1 | Build | `dotnet build --configuration Release` | S-3 |
| C-2 | Tests | `dotnet test --configuration Release --no-build` | S-3 |
| C-3 | Package graph sanity | `./build-local.ps1 -SkipTests` (pack order and `UseProjectReferences=false` path) when csproj/packaging files change | S-3 |
| C-4 | Full local pipeline | `./build-local.ps1` | S-4 for medium/high risk |

## 4. Exploration policy [extend]

- **Alternatives required:** ≥2 candidate approaches for any change above low risk, including the do-nothing baseline where sensible.
- **Comparison criteria:** fit with existing conventions, blast radius on package/dependency graph, reversibility, test coverage cost.
- **Decision rule:** prefer the smallest change that satisfies the acceptance properties; record the rejected alternatives and why in the Continuity Pack.

## 5. Decomposition and ownership protocol [extend]

- **How work is split:** single-agent missions by default; split only at assembly or test-project boundaries.
- **Ownership boundaries:** `src/` production code vs `tests/` test code; shared kernel changes require extra care because every project depends on them transitively.
- **Interface expectations:** public API changes must be deliberate and listed in the Merge-Readiness Pack.
- **Handoff rules:** Continuity Pack required at every handoff and reset point.

## 6. Escalation triggers [core]

| ID | Condition | Target role | Risk tier | Urgency |
|---|---|---|---|---|
| T-1 | Persisted or wire format change (serialization, EventSource/Subject value formats, storage schemas) | repo owner | high | blocking |
| T-2 | Public package API or namespace change beyond what the brief approves | repo owner | high | blocking |
| T-3 | New external NuGet dependency | repo owner | medium | blocking |
| T-4 | Divergence from the conceptual plan that changes scope, touch set, or acceptance properties | repo owner | per brief risk tier | blocking |
| T-5 | Security-relevant change (auth, claims, tenant handling) | repo owner | high | blocking |

Routing metadata required on every Consultation Request Pack: `id`, `owner`, `target_role`, `risk_tier`, `urgency`, `status`, `trigger`, `mission`.

## 7. Required outputs [core]

| Output | When | Required fields |
|---|---|---|
| Continuity Pack | Every reset point | all [core] |
| Consultation Request Pack | On any T-n | all |
| Merge-Readiness Pack | S-4 | [core] + executed plan and divergence map (§9) |
| Resolution Record | Each consult and merge decision | all [core] |

## 8. Layered readiness and integration scheduling [extend]

| Level | Definition (testable) |
|---|---|
| Code complete | C-1 and C-2 pass for the touched scope |
| Merge-ready | Merge-Readiness Pack approved by repo owner; docs currency per MP-cascade-core R-8 verified |
| Integration-ready | C-4 passes on the merged result |
| Right time to land | No open CRPs; dependents' builds verified |

- **Sequencing / timing rules:** package-consuming projects must build against project references before packing; pack order in `build-local.ps1` reflects dependency order and must be updated when the graph changes. C-3 pack-order verification should also assert `CascadeEsdm.Contracts` is depended on explicitly only by `CascadeEsdm.SharedKernel.Abstractions` — downstream packages consume it transitively (RR-0001, MP-cascade-core@2#R-9).

## 9. Plan ledger and divergence rules [extend]

- The executed plan and divergence map are captured in the Merge-Readiness Pack.
- **Divergences requiring approval:** any change to scope, touched boundaries, public interfaces, or persisted formats.

## 10. Commands and triggers [extend]

| Name | Kind | Fires when | Does | Accessible to | Wired in |
|---|---|---|---|---|---|
| build-local | deterministic | manual / release | Full restore → build → test → pack with local feed | both | manual |
| pr-validation | deterministic | PR opened/updated | Restore, build, test with coverage on ubuntu | both | CI (`.github/workflows/pr-validation.yml`) |

## 11. Traceability and explainability [extend]

- **What is logged when a gate or trigger runs:** check commands and outcomes recorded in the Continuity Pack; CI runs linked from PRs.
- **Where logs and traces live:** CI artifacts (trx, coverage) under GitHub Actions; local runs in terminal output referenced from packs.
- **How packs link to them:** Continuity Pack cites command + outcome; Merge-Readiness Pack cites CI run URLs.
- **Agent-authored GitHub comments:** when using the GitHub CLI or API to write or reply to PR comments, prefix the comment body with `**devin**` so agent output is visually distinct from the repo owner's own comments.

## Changelog

| Version | Date | Change | Source | Approved by |
|---|---|---|---|---|
| 1 | 2026-12-07 | Initial | MB-0001 drafting | Tim Genge |
| 2 | 2026-12-08 | C-3 verification extended: assert Contracts is referenced explicitly only by SharedKernel.Abstractions | RR-0001 | Tim Genge |
| 3 | 2026-12-08 | Entry-gate TFM note: `CascadeEsdm.ReadModel` is `net10.0`-only (net8.0 target dropped) | MB-0004 | Tim Genge |
| 4 | 2026-12-21 | Agent-authored GitHub PR comments written through the GitHub CLI or API must be prefixed with `**devin**` | Tim Genge direct instruction during MB-0007 review | Tim Genge |
