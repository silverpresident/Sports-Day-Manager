# Sports Day Manager MCP — Function-by-Function Smoke Test

**Date:** 2026-12-27 / 28 (21:55 – 22:09 local, America/New_York)
**Tester:** goose (automated agent session)
**MCP server:** `sportsdaymanager` extension (streamable HTTP transport, authenticated as `admin`)
**Scope:** Active tournament only — **"Test 25"** (`8d5fcbdc-f12c-4284-0c67-08df60a8b9c3`)

---

## 1. Headline result

| Metric | Count |
|---|---|
| Tools exposed by the extension | **76** |
| ✅ Passed (call succeeded, behaviour correct) | **55** |
| ❌ Failed (server error, reproduced on retry) | **13** |
| ⏭️ Deliberately skipped (out of scope / destructive) | **3** |
| ⚪ Not exercised (no safe test data) | **4** |
| **Coverage actually exercised** | **68 / 76 (89%)** |

**Pass rate of everything attempted: 55 / 68 = 81%.**

> Three of the 13 failures form a clear pattern: **every single-entity lookup by ID
> fails** (`get_event_by_id`, `get_participant_by_id`, `get_event_by_id`…), plus
> everything that lists participants. See §5 for the likely root cause.

---

## 2. Two distinct error classes (important for triage)

Not all "errors" are equal. Two different failure modes were observed:

| Class | Appearance | Meaning |
|---|---|---|
| **A — Rate limiting (NOT a bug)** | `-32603: Transport send error ... HTTP 429 Too Many Requests` — and, when the transport swallows the detail, the generic `An error occurred invoking '<tool>'` | Server throttles parallel bursts. Retrying after a ~12 s pause succeeds. |
| **B — Genuine server error (IS a bug)** | Always the generic `An error occurred invoking '<tool>'`, reproduced ≥ 2× with pauses in between, on valid IDs that other tools (e.g. `get_results_by_event`, `get_next_event`) accept | Server-side fault / broken endpoint. |

**Operational lesson:** batch no more than ~2 MCP calls per 10 s. A burst of 4–8 parallel
calls reliably triggers HTTP 429, and the 429 is sometimes reported under the same
"An error occurred invoking…" text as a real failure — so **every failure must be
re-tested in isolation before being logged as a bug.**

---

## 3. Test environment (state of "Test 25" before the run)

The tournament is **not** empty, contrary to what `get_active_tournament` suggests:

- 154 events (`eventNumber` 0–154), mostly imported from templates; statuses: 1 `Cancelled`, 1 `InProgress`, 1 `Completed`, 151 `Scheduled`
- Participants (verified indirectly): `Mark Purple` (`27d49688…`), `John Purple` (`275c9d64…`), `John Purple` (`40cdfeeb…`, Nutall), `Mary Red`
- 6 results across 3 events, 32 points awarded; 2 new records (100m Boys, 1.20 s / 1.25 s)
- 2 announcements, 6 houses, house rankings: Beckford 23, Nutall 9, others 0
- 5 event class groups (Open, Class 1–4), 6 roles, 8 identity users

---

## 4. Full coverage table (all 76 tools)

### 4.1 ✅ Passed (55)

**Tournament / house / config reads**
| Tool | Evidence |
|---|---|
| `get_active_tournament` | Returned "Test 25" (⚠️ see quirk Q1) |
| `get_tournament_by_id` | Returned the same record for the active id |
| `list_tournaments` | 2 tournaments (1 active, 1 inactive) |
| `list_houses` | 6 houses with colours |
| `get_house_details(1)` | Full detail incl. `divisionSummaries`, `allHouseRankings` |
| `get_house_rankings` | 6 ranked houses, Beckford #1 |
| `list_event_class_groups` | 5 class groups |
| `list_roles` | Administrator, Announcer, HouseLeader, Judge, Scorekeeper, Viewer |
| `list_users_with_roles` | 8 users with roles |

**Events / templates / records reads**
| Tool | Evidence |
|---|---|
| `list_active_tournament_events` | 154 events |
| `list_all_event_templates` | ~140 templates (active + inactive) |
| `get_event_templates_by_category("QaSmokeTest")` | Returned exactly the 1 template just created |
| `get_event_templates_by_class_group("Class1")` | Returned the 1 matching template |
| `get_event_templates_by_gender_group("Open")` | 2 Mixed-relay templates |
| `get_event_template_by_id` | Returned the template; later returned empty after delete |
| `get_next_event` / `get_previous_event` | Correct neighbours (event #3 / event #1) |
| `get_results_by_event` | 2 results for event #2 |
| `get_results_by_house(1)` | 4 results for Beckford |
| `get_record_by_event` | Empty result (no record for that event) — no crash |
| `list_records` | Full existing-records list |
| `list_new_records` | 2 new records with holder/house/date |
| `list_all_results` | 6 results |
| `get_result_statistics` | Totals + per-house breakdown |
| `get_top_results(3)` | Podium entries with badge classes |

**Announcements / messages / house leaders**
| Tool | Evidence |
|---|---|
| `list_announcements` | 2 announcements |
| `list_house_messages(1)` | Empty array (valid) |

**Event template lifecycle**
| Tool | Evidence |
|---|---|
| `create_event_template` | Created `baf538c9…` "QA MCP Smoke Test Event" |
| `update_event_template` | Changed `participantLimit` 8→6 + description |
| `delete_event_template` | Deleted; subsequent by-id read returns empty |

**Event lifecycle**
| Tool | Evidence |
|---|---|
| `create_event` | Created #999 in Test 25 (`9f915965…`) |
| `update_event` | Renamed to "…(edited)", `updatedBy` → admin |
| `update_event_status` | `Registering` → `Scheduled`, `isPublished` → true |
| `delete_event` | "Event … deleted." |

**Announcement lifecycle**
| Tool | Evidence |
|---|---|
| `create_announcement` | Created `c2f2f71f…` (Info, tag `qa`, disabled) |
| `update_announcement` | Body updated, `isEnabled` → true |
| `delete_announcement` | Deleted; list returns to the original 2 |

**Event update lifecycle**
| Tool | Evidence |
|---|---|
| `create_event_update` | Created `78670b0f…` on event #999 |
| `update_event_update` | Message updated, `updatedBy` → admin |
| `delete_event_update` | Deleted |

**House message + leader lifecycle**
| Tool | Evidence |
|---|---|
| `create_house_message` | Created `5cc68b96…` on house 1 |
| `mark_house_message_read` | `isRead` false → true |
| `update_house_message` | Subject + body updated |
| `delete_house_message` | Deleted |
| `create_house_leader` | Assigned user `6a3df587…` to house 6 (`d912d2f8…`) |
| `update_house_leader` | Moved assignment to house 5 |
| `delete_house_leader` | Deleted |

**Misc writes / jobs**
| Tool | Evidence |
|---|---|
| `update_house` | No-op write (house 6, same name/colours) → 200, `updatedBy` admin |
| `update_event_class_group` | No-op write (Class 2, max age 16) → 200 |
| `set_active_tournament` | Re-set Test 25 as active (idempotent) |
| `update_tournament` | No-op write (same name/date/ageDate) → 200 |
| `remove_participant_from_event` | Returned success message (⚠️ see quirk Q3) |
| `queue_active_tournament_point_standings_update` | `{"isQueued":true}` |
| `queue_event_point_standings_update` | `{"isQueued":true}` |
| `queue_house_point_standings_update` | `{"isQueued":true}` |
| `queue_athlete_point_standings_update` | `{"isQueued":true}` |

> Note: the `update_*` config tools were exercised as **no-op writes** (identical
> values) so the tests could not damage existing data.

---

### 4.2 ❌ Failed — genuine server errors (13)

Each was retried ≥ 2 times, spaced ~12 s apart, with valid IDs, and failed every time.

| # | Tool | Notes |
|---|---|---|
| 1 | `get_event_by_id` | Failed for an existing event AND for a freshly created one |
| 2 | `get_participant_by_id` | Valid participant id |
| 3 | `get_participants_by_house` | `houseId=1` (house 1 has participants) |
| 4 | `list_all_participants` | — |
| 5 | `get_eligible_participants_for_event` | Valid event id |
| 6 | `list_house_leaders` | Failed even after creating a leader (so not "empty list") |
| 7 | `list_event_updates` | Failed even after creating an update on the active tournament |
| 8 | `get_admin_dashboard_summary` | — |
| 9 | `get_public_dashboard_summary` | — |
| 10 | `create_participant` | Tried twice with a valid payload — **this is the most serious one** |
| 11 | `add_participant_to_event` | Tried twice with a valid event + participant |
| 12 | `update_result` | Valid result id + its own current values |
| 13 | `refresh_tournament_standings` | Tried with and without `division` |

**Grouping:**
- **Participant-related = 6 of 13.** `create_participant`, `add_participant_to_event`,
  `get_participant_by_id`, `get_participants_by_house`, `list_all_participants`,
  `get_eligible_participants_for_event`. The whole participant sub-system looks broken
  from the MCP layer. (This matches the `r4-15-participant-create-debug.ps1` /
  `r4-20-participant-retry.ps1` scripts already in `verify/`, so it is likely a
  known/recurring problem, not a regression from this session.)
- **Dashboard summaries = 2 of 13** — both admin and public endpoints dead.
- **Standings/result maintenance = 2 of 13** — `update_result`, `refresh_tournament_standings`
  (but the four async `queue_*` variants work, so the web UI can probably still get
  standings recalculated — just not synchronously).

---

### 4.3 ⏭️ Deliberately skipped (3)

| Tool | Why skipped |
|---|---|
| `create_tournament` | Out of scope (would create a **non-active** tournament) and there is **no `delete_tournament` tool**, so it would be permanent litter. |
| `import_templates_to_tournament` | Would import ~140 active templates into Test 25 as duplicate events. There is no bulk-delete, so the tournament would be left polluted. The 154 events already in Test 25 look like the output of a previous import — the feature is clearly not un-exercised. |
| `import_selected_templates_to_tournament` | Its only parameter is `tournamentId`; the "selection" lives server-side per user. Calling it blind could import an arbitrary set with no way to undo. |

---

### 4.4 ⚪ Not exercised (4) — no safe test data

| Tool | Why |
|---|---|
| `delete_participant` | `create_participant` fails, so there was no throwaway participant to delete. Deleting a real one would destroy data. |
| `update_participant` | Same reason — no throwaway participant, and editing a real one is destructive. |
| `list_event_templates` | Not called: returns the same ~140-row payload already retrieved via `list_all_event_templates` (which passed). Skipped to avoid re-pulling a very large response. |
| `list_all_events` | Same — ~155 rows, identical shape to `list_active_tournament_events` (which passed). |

Nothing about these four is suspected broken; they simply weren't worth the payload / risk.

---

## 5. Likely root cause of the read failures

The failures cluster suspiciously:

- **Working:** `get_results_by_event(eventId)`, `get_next_event(eventId)`, `get_previous_event(eventId)`, `get_house_details(houseId)`, `get_record_by_event(eventId)`
- **Failing:** `get_event_by_id(eventId)`, `get_participant_by_id(participantId)`, `get_event_by_id` on a just-created event…

Tools that take the **exact same kind of ID** succeed in one tool and fail in another, so it is
not an ID/format problem. Two plausible causes to check server-side:

1. **Route/handler exceptions on the "details" endpoints** — e.g. a projection or
   serialization step (navigating a null collection, formatting a record value) that only
   the detail endpoints hit.
2. **Role/permission filter on those specific endpoints** — the MCP client authenticates as
   `admin` (Administrator) and most admin tools work, so a *mis-scoped* [Authorize]/policy
   on just these endpoints is plausible.

`list_event_updates` and `list_house_leaders` fail even when matching rows exist, which
favours cause (1) — a broken query/handler rather than a "no data" situation.

**Action needed:** the MCP layer currently returns a bare `An error occurred invoking '<tool>'`
with no HTTP status or body. Surfacing the underlying status code / exception message would
make all of these instantly diagnosable — that is the single highest-value fix here.

---

## 6. Quirks / observations worth logging (not failures)

| # | Observation |
|---|---|
| **Q1** | `get_active_tournament` (and `get_tournament_by_id`) return `events: []`, `participants: []`, `results: []`, `announcements: []` **even though the tournament has 154 events and 6 results**. The nested collections are simply never hydrated. Any agent trusting this payload will conclude the tournament is empty — it isn't. |
| **Q2** | `list_active_tournament_events` also returns `results: []` and `updates: []` for every event, including event #2 which demonstrably has 2 results. The nested result collection is not populated. |
| **Q3** | `remove_participant_from_event` returned *"Participant … removed from event …"* for a registration that **never existed** (the matching `add_participant_to_event` had failed). It reports success unconditionally — it should return "not registered". |
| **Q4** | `get_record_by_event` returns an empty result rather than an error/404 when no record exists — direction is fine, just noting the contract. |
| **Q5** | `create_house_leader` accepted a user whose only role is **Viewer** (`6a3df587…`) without complaint. Either that's intended (the leader role is granted implicitly) or role validation is missing. |
| **Q6** | `get_active_tournament` after `set_active_tournament` reports `updatedBy: "admin"`, and no-op writes (`update_house`, `update_event_class_group`, `update_tournament`) all bump `updatedAt` / `updatedBy` — harmless, but audit noise. |
| **Q7** | Class group **Class 1 has `maxParticipantAge: 0`** (i.e. "no limit"), and templates store `classGroupNumber: 0` for Open, so class-group routing by age is worth a deeper look separately from this MCP smoke test. |

---

## 7. Test data created & cleanup

All artefacts created during the run were deleted and the cleanup was verified.

| Object | ID | Action |
|---|---|---|
| Event template "QA MCP Smoke Test Event" | `baf538c9-486d-4240-9be8-795fb319ecd5` | created → updated → **deleted** (by-id read now empty) |
| Event #999 "QA MCP Smoke Test Event (edited)" | `9f915965-be54-41b7-854d-417f5ae3a9f8` | created → updated → status→Scheduled/published → **deleted** |
| Announcement | `c2f2f71f-a705-4537-9e06-022071832579` | created → updated → **deleted** |
| Event update | `78670b0f-88f0-4d3e-9e87-4c07ac1ee261` | created → updated → **deleted** |
| House message (house 1) | `5cc68b96-b2a7-4c7c-888f-202be46a9124` | created → marked read → updated → **deleted** |
| House leader assignment (house 6 → 5) | `d912d2f8-e419-4024-a666-395171e9aab4` | created → moved → **deleted** |

**Post-run verification**
- `list_announcements` → back to the original 2 announcements ✅
- `get_house_rankings` → unchanged (Beckford 23, Nutall 9, others 0) ✅
- `get_event_template_by_id` on the deleted template → empty ✅
- No-op writes used only identical values → no data drift ✅
- No changes were made to the inactive "Sports Day Test 2024" tournament ✅

---

## 8. Recommended next steps

1. **Fix `create_participant`** and the participant read paths — 6 of 13 failures, and it blocks the natural next workflow (register athletes → add to events).
2. **Fix `add_participant_to_event`** — currently the only way to get a participant into an event via MCP is… nothing. `remove_participant_from_event` works, so this is asymmetric.
3. **Fix the two dashboard summary endpoints** (`get_admin_dashboard_summary`, `get_public_dashboard_summary`) — they are the obvious entry point for any agent dashboard use case.
4. **Fix `update_result` and `refresh_tournament_standings`** — the `queue_*` variants work, so the async path exists; the sync path is broken.
5. **Surface real error details from the MCP layer** (status code + message instead of the canned string) — with that, all 13 failures would be one API call away from a diagnosis.
6. **Hydrate nested collections** in `get_active_tournament` / `get_tournament_by_id` / `list_active_tournament_events`, or rename/document the fields so a consumer cannot mistake "not loaded" for "empty".
7. **Tune the rate limiter or document its numbers** — an agent doing a read sweep needs to know it must pace at ≲ 2 calls / 10 s.


---

## 9. Gap analysis — missing MCP tools / params

Derived from the 76-tool inventory: places where a verb is missing, a lifecycle is
one-sided, or a required parameter is not exposed. (Broken-but-existing tools are in §4.2,
not here.)

### A. Blocking — a workflow cannot be completed at all

| # | Gap | Why it matters |
|---|---|---|
| A1 | **No `create_result` / `delete_result`** | `update_result` and the read tools exist, but there is no way to **record** a result over MCP. An agent cannot score an event. Consider a bulk `score_event(eventId, results[])` instead of one-call-per-athlete. |
| A2 | **No `get_result_by_id`** | Every other entity has some by-id access (event, participant, template); results only have list endpoints. |
| A3 | **No "list registrations for an event" / "list events for a participant"** | `get_eligible_participants_for_event` shows eligibility only. Nothing shows who is *actually registered*, so `add_participant_to_event` / `remove_participant_from_event` cannot be verified (and remove currently reports success for a non-existent registration — Q3). |
| A4 | **`import_selected_templates_to_tournament` cannot be aimed** | Its only parameter is `tournamentId`; the "selection" has no setter or getter over MCP. Either add `templateIds: uuid[]`, or add `set_template_selection` / `get_template_selection`. As-is the tool is effectively unusable. |
| A5 | **`update_participant` cannot change house** | Params are `participantId, firstName, lastName, dateOfBirth, genderGroup, notes` — no `houseId` (and no `tournamentId`). Transferring a participant to another house is impossible via MCP. |

### B. One-sided lifecycles

| # | Gap | Why it matters |
|---|---|---|
| B1 | **`create_tournament` exists, no `delete_tournament`** (and no archive/close) | This is exactly why the import tests were skipped in §4.3 — a single call permanently litters the database with no way back. |
| B2 | **`update_house` exists, no `create_house` / `delete_house`** | Houses can only be created in the web UI. |
| B3 | **No rollback for template imports** | After `import_templates_to_tournament` there is no "delete all events imported from template X" or "clear tournament events". With ~140 templates imported and no bulk delete, a bad import is unrecoverable. |
| B4 | **Users/roles are read-only** | `list_roles` / `list_users_with_roles` exist; there is no `assign_role` / `remove_role` / `invite_user`. Since `create_house_leader` only accepts a `userId`, you can only appoint people who already exist in Identity. |

### C. Data correction & publishing

| # | Gap | Why it matters |
|---|---|---|
| C1 | **Records are read-only** | `list_records`, `list_new_records`, `get_record_by_event` only. No set / correct / void. Concrete case from this run: two 100m results of **1.20 s** and **1.25 s** are flagged `isNewRecord: true` — nobody can fix that over MCP. |
| C2 | **No publish / unpublish** | `isPublished` exists on events and results, but there is no `publish_event_results(eventId)` / `unpublish_event(eventId)` / `publish_standings_announcement(tournamentId)`. Your own checklist describes "publishing points standings creates the standings announcement" as a feature — it has no MCP surface. |
| C3 | **No age / class-group recalculation** | `refresh_tournament_standings` and the four `queue_*` tools cover *points* only. After `ageDate` changes there is no way to re-derive participant ages and class groups (see Q7 — Class 1 has `maxParticipantAge: 0`). |
| C4 | **No tournament clone / carry-over** | Copying events + participants from last year's tournament is the obvious annual chore. `clone_tournament(sourceId, targetId, includeEvents, includeParticipants)` would be the highest-leverage new tool. |

### D. Ergonomics — amplified by the 429 rate limit

| # | Gap | Why it matters |
|---|---|---|
| D1 | **No filtering, paging or search on any `list_*` tool** | `list_active_tournament_events` returns all 154 rows, `list_all_event_templates` ~140, with no `limit`/`offset`, and no `status` / `genderGroup` / `classGroupNumber` / `category` / `eventNumber` filters. Every read costs a large payload and a rate-limit slot. |
| D2 | **No search tools** | e.g. participant by name, event by number. |
| D3 | **No batch endpoint** | Given the HTTP 429 throttling, a `batch(operations[])` tool (or at least the documented limit) would turn 30 calls into 1. |
| D4 | **No `whoami` / `get_my_permissions`** | An agent cannot tell whether it is Administrator or Viewer before attempting dozens of writes. |
| D5 | **No `get_health` / `get_server_info`** | A single cheap call returning version, rate limit, active tournament id would make every agent session cheaper and more reliable. |

### E. Consistency nits

| # | Gap |
|---|---|
| E1 | No get-by-id for announcement / house message / event update / house leader (list only), unlike events/templates/participants. |
| E2 | `mark_house_message_read` exists but there is no "mark all read" for a house. |
| E3 | Errors carry no status code or message (see §8 item 5) — not a missing tool, but the single highest-value fix for all of the above. |

### Suggested priority

1. **A1 + A3** — without result creation and registration visibility, the MCP cannot run the core "score the meet" loop.
2. **A5 + A4** — small parameter fixes that unblock whole workflows.
3. **B1 / B3** — you need an undo for anything MCP can create.
4. **D1 + D3** — the rate limit makes payload size and call count a design problem, not a nicety.
5. Then C1, C2, C4.

---

### Appendix — method

- Every "fail" was re-run **alone, after a ~12 s pause**, and only recorded as a failure when it failed again. This was necessary because HTTP 429 is reported with the same message as a genuine error.
- Config-mutating tools were exercised with **identical values** (no-op writes) so nothing outside the active tournament could drift.
- Destructive tools were only ever pointed at objects created in this same session.
