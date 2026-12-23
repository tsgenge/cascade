---
id: MRP-MB-0000
title: <short title>
mission: MB-0000@<version>
runbook: WR-<slug>@<version>
mission_runbook: none        # WR-MB-0000@<version>, only when the mission deviates
mentorship: MP-MB-0000@<version>   # mission pack in force at delivery
mentorship_packs:        # its sources
  - MP-<slug>@<version>
resolutions: []          # RR IDs relied on
readiness: incomplete    # incomplete | code-complete | merge-ready | integration-ready | right-time-to-land
branch: <delivery branch>
reviewed_commit: <implementation SHA>
pr: pending              # pending | PR URL
risk_tier: <low | medium | high>  # current highest tier after checking the delivered diff
challenge_status: pending # not-required for low; pending | satisfied for medium/high
created: <YYYY-MM-DD>
review_outcome: pending  # pending | accepted | changes-required | rejected
review_resolution: none  # none | RR ID for this round
---

# MRP-MB-0000: <title>

## Summary [core]

<!-- At most 5 lines: readiness, AC status counts, challenge status, open risks, decisions needed. -->

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| | | | | | |

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1 | | <!-- pointer --> | pass / fail / partial / not verified |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-# | | | |

- **New tests added:**
- **Edge and failure cases covered:**
- **Property-style checks:**
- **Relevant logs:**

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:**
- **Complexity signals:**
- **Change coherence** (touch set matches scope):
- **Style adherence:**

## 4. Rationale and trade-offs [core]

- **What was done:**
- **Why this approach:**
- **Alternatives considered and why rejected:**

### Case Against Merge [core]

<!-- Low: optional (`not-required`). Medium: required; another model is recommended. High: requires a different model or a human other than the change author. Ask: “What is the strongest reason this should not merge? Which AC or evidence could be wrong or missing? What failure remains untested?” -->

| Reviewed commit | Challenger | Model | Counterargument, missing ACs and evidence checked | Disposition / residual risk |
|---|---|---|---|---|
| | | | | |

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| | | none / <what changed> | |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| | | | |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run        # test-run | benchmark | scan | log | trace | screenshot | exploration
    pointer: <path or URL>
    checksum: <optional>
    access: internal      # public | internal | restricted
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0000@<version>
- **Workflow Runbook:** WR-<slug>@<version>
- **Mission Runbook:** none / WR-MB-0000@<version>
- **Mentorship Packs:** MP-MB-0000@<version>, derived from MP-<slug>@<version>
- **Resolution Records:**
- **Consultation Request Packs raised:**
- **Key tool outputs / logs / traces:**

## 9. Risk and rollout plan [core]

- **Blast radius:**
- **Backward compatibility:**
- **Rollout steps:**
- **Rollback plan:**
- **Open risks:**

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:**
- **Data-handling constraints:**
- **Retention expectations:**

## 11. Integration readiness and timing [extend]

- **Dependencies:**
- **Compatibility notes:**
- **Recommended sequencing:**
- **Flags:**

## 12. Revision history [core]

<!-- Record the pack author for each revision; use the exact model ID or unknown. -->

| Reviewed commit | Date | Pack change | Author | Model |
|---|---|---|---|---|
| | | | | |
