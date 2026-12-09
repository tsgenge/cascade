---
id: RR-0008
title: Rename event stream listener to event stream publisher
status: active
risk_tier: medium
triggered_by:
  - CRP-0007
mission: MB-0005@3
decided_by: Tim Genge
approved_by: Tim Genge
decided: 2026-12-09
supersedes: none
superseded_by: none
---

# RR-0008: Rename event stream listener to event stream publisher

## 1. Decision outcome [core]

- **Decision:** Rename the feature's public surface from "listener" to "publisher" before merge:
  - `AddEventStreamListener` → `AddEventStreamPublisher` (`WriteModelBuilderExtensions`)
  - `EventStreamListenerBuilder` → `EventStreamPublisherBuilder` (file renamed)
  - `EventStreamListener` → `EventStreamPublisher` (internal class, file renamed)
  - `EventStreamListenerMarker` → `EventStreamPublisherMarker`
  - Docs: `docs/EventStreamListener.md` → `docs/EventStreamPublisher.md`; prose updated in `CompositionUsage.md`, `README.md`, `ai-context/cascade-esdm.md`
  - Tests renamed likewise (`EventStreamPublisherTests`, `EventStreamPublisherBuilderTests`, `EventStreamPublisherEnvironment`); ASB test subscription renamed `event-stream-listener` → `event-stream-test`
  - `IEventStreamFeed<TDocument>` unchanged — it names the source, not the direction
- **Approved option:** CRP-0007 Option A.
- **Scope of approval:** Rename only. No behavioural change.

## 2. Rationale and trade-offs [core]

- **Why chosen:** The component publishes write-model output to the pub/sub topic; consumers are policies today but more likely view projectors tomorrow. "Publisher" describes the direction and matches bus pub/sub vocabulary; "Listener" implied a consumer role and would collide with `PolicyListener` (which genuinely consumes via `IMessageReceiver`).
- **Key trade-offs accepted:** Mechanical churn across src/tests/docs; mild word overlap with `CascadeEsdm.EventExtractor`'s build-time "publish" semantics (distinct lifecycle — accepted).
- **Rejected and why:** Option B (keep "Listener") misdescribes direction and risks future conceptual collision; Option C alternatives (Broadcaster/Relay) are less standard than publisher/subscriber.

## 3. Constraints and follow-on rules [core]

- MUST: use "publisher" vocabulary for this feature going forward; `PolicyListener`/`AddPolicyListener` keep "listener" (they consume).
- MUST NOT: rename `IEventStreamFeed` — feed names the source stream, not the publishing direction.
- **Operational limits:** none.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | repo owner / mission approver | medium | 2026-12-09 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-0007
- **Evidence relied on:** Human reasoning on directionality ("output from the write model into the pub/sub ether… subs could be policies… or View projectors"); pub/sub naming symmetry with `IMessageSender`.
- **Tool outputs:** `dotnet build Cascade.Esdm.slnx -c Release` — 0 errors; `dotnet test tests/CascadeEsdm.WriteModel.Tests` — 281/281 pass incl. renamed functional test.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none | — |
| Workflow Runbook (repo, `docs/runbooks/`) | none | — |
| Workflow Runbook (mission delta) | none | — |
| Mission Brief (active / template) | MB-0005: resolutions += RR-0008; CRP-0007 marked resolved; MRP/CP updated to publisher names | applied |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** Mission title/brief/CRP filenames retain "listener" historically — they record the decision process; all shipped API, docs, tests, MRP, and CP now use "publisher".
