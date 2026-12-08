---
id: RR-0003
title: AutoMapper upgrade to 16.3.0 under dual commercial/OSS license
status: active
risk_tier: medium
triggered_by:
  - CRP-0003
mission: MB-0003@1
decided_by: Tim Genge
approved_by: Tim Genge
decided: 2026-12-08
supersedes: none
superseded_by: none
---

# RR-0003: AutoMapper upgrade to 16.3.0 under dual commercial/OSS license

## 1. Decision outcome [core]

- **Decision:** Upgrade `AutoMapper` from `13.0.1` to `16.3.0` (first patched line with a `net8.0` asset) and port the `MapperConfiguration` call sites for the v15+ `ILoggerFactory` constructor requirement; license-key enforcement is log-only, so no key is required for build/test — obtain a Community/commercial key before production ship.
- **Approved option:** CRP-0003 Option B ("License + upgrade").
- **Scope of approval:** Covers the version bump, the `MapperConfiguration` ctor call-site changes in `CascadeEsdm.ReadModel` and `CascadeEsdm.ReadModel.Tests`, and license-key plumbing if/when a key is supplied. Does NOT cover upgrading to 17.x (no `net8.0` asset → TFM warnings on ReadModel's `net8.0;net10.0` target) or removing AutoMapper.

## 2. Rationale and trade-offs [core]

- **Why chosen:** Eliminates all three high-severity advisories (GHSA-6vhm-j9h7-f9gh, GHSA-gpwp-5797-mjff, GHSA-rvv3-g6hj-g44x); 16.3.0 is the minimum fixed version that keeps the `net8.0` target warning-free.
- **Key trade-offs accepted:** Dual commercial/RPL-1.5 license replaces MIT — Community edition is free under $5M revenue but a key should be registered for production; 17.0.0 deferred for TFM compatibility.
- **Rejected and why:** Option A (stay 13.0.1) leaves known high-severity DoS advisories; Option C (remove AutoMapper) is disproportionate for a package-upgrade mission.

## 3. Constraints and follow-on rules [core]

- MUST: keep `net8.0` and `net10.0` targets of `CascadeEsdm.ReadModel` warning-free; preserve mapping behavior verified by `CascadeEsdm.ReadModel.Tests`.
- MUST: obtain/register an AutoMapper license key (Community edition eligible) before any production deployment; enforcement is log-only so nothing breaks without it.
- SHOULD: pass `LicenseKey` via configuration once available rather than hard-coding.
- **Operational limits:** If the 16.3.0 port surfaces behavioral mapping changes beyond ctor/API adaptation, stop and return to CRP-0003.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner / mission approver | medium | 2026-12-08 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0003
- **Evidence relied on:** GHSA-6vhm-j9h7-f9gh / GHSA-gpwp-5797-mjff / GHSA-rvv3-g6hj-g44x (fixed in 15.1.4, 16.3.0); AutoMapper v15 release notes (dual license, `ILoggerFactory` ctor); AutoMapper licensing FAQ (log-only enforcement; Community edition free <$5M revenue); nuspec TFMs (16.3.0 has net8.0; 17.0.0 does not).
- **Tool outputs:** `dotnet list package --vulnerable --include-transitive` pre/post upgrade.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none | — |
| Workflow Runbook (repo, `docs/runbooks/`) | none | — |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0003: resolutions += RR-0003; §8 row; version bump; non-goal "license-skipped packages" annotation | applied (MB-0003@2) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** 17.x deferred pending a `net8.0`-compatible release or a ReadModel retarget decision.
