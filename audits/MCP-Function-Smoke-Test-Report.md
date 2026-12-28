# Sports Day Manager MCP — Function-by-Function Smoke Test

**Date:** 2026-12-27 21:55 → 2026-12-28 00:39 (local, America/New_York)
**Tester:** goose (automated agent session)
**MCP server:** `sportsdaymanager` extension (streamable HTTP transport, authenticated as `admin`)
**Scope:** Active tournament only — **"Test 25"** (`8d5fcbdc-f12c-4284-0c67-08df60a8b9c3`)

**Document map:** §1–§8 = round 1 (initial smoke test, 76 tools) · §9 = gap analysis ·
§10 = round 2 (re-test after fixes, ~100 tools) · **§11 = round 3 (operational walkthrough, 2026-12-27 23:19 → 2026-12-28 00:39)**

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

## 10. Round 2 — post-fix re-test (2026-12-27, 23:14–23:30)

After the fix release the extension was **re-enabled** (`extensionmanager` reported the old
registration "not valid" — the stale tool cache had to be refreshed) and re-testing
started over. The extension now also publishes its own catalogue at
`sportsday://documentation/mcp-tools`, which was read and used as the source of truth.

### 10.1 Catalogue changed: 76 → ~100 tools

**~24 new tools appeared**, which map almost 1:1 onto the §9 gap analysis:

| Gap (§9) | Delivered as | Result |
|---|---|---|
| A1 create/delete result | `create_result`, `delete_result`, `score_event` | ✅ all work |
| A2 get result by id | `get_result_by_id` | ✅ works |
| A3 registration visibility | `list_event_registrations`, `list_participant_registrations` | ✅ work |
| B1/B3 tournament & import rollback | `delete_tournament_events`, `clone_tournament` | `clone_tournament` ✅; `delete_tournament_events` ⚠️ (see 10.4) |
| B4 users & roles | `create_user`, `assign_role`, `remove_role` | ✅ all work |
| C1 records | `update_event_record` | ✅ works |
| C2 publishing | `publish_event_results`, `set_event_publication` | ✅ both work |
| C4 clone | `clone_tournament` | ✅ works |
| D4/D5 system | `whoami`, `get_server_info` | ✅ both work |
| E1 by-id getters | `get_announcement_by_id`, `get_house_message_by_id`, `get_event_update_by_id`, `get_house_leader_by_id` | ✅ all work |
| E2 mark all read | `mark_all_house_messages_read` | ✅ works |
| — | `change_participant_house`, `change_participant_tournament` | `…tournament` ✅, `…house` ❌ (see 10.3) |

### 10.2 Fixed — all 13 round-1 failures verified as resolved (except 1)

| Previously failing tool | Round 2 |
|---|---|
| `create_participant` | ✅ works (age 14 → Class 3 auto-assigned) |
| `get_participant_by_id` | ✅ |
| `get_participants_by_house` | ✅ ⚠️ returns participants from **all** tournaments (see 10.5) |
| `list_all_participants` | ✅ |
| `get_eligible_participants_for_event` | ✅ |
| `add_participant_to_event` | ✅ (creates a registration row with `points:0`) |
| `get_event_by_id` | ✅ — and now hydrates `results` + `updates` (round-1 Q2 resolved) |
| `list_house_leaders` | ✅ |
| `list_event_updates` | ✅ |
| `get_admin_dashboard_summary` | ✅ |
| `get_public_dashboard_summary` | ✅ (⚠️ see 10.5) |
| `update_result` | ✅ placement 3 → 6 points recalculated |
| `refresh_tournament_standings` | ❌ **still failing** — see 10.3 |

Plus previously untested/one-sided tools now confirmed: `update_participant` ✅,
`delete_participant` ✅, `create_tournament` ✅, `import_templates_to_tournament` ✅
(152 events imported), `import_selected_templates_to_tournament` ✅ (returns `[]` — no
selection exists over MCP, so gap A4 is only half closed).

### 10.3 Still broken (3)

| Tool | Evidence |
|---|---|
| `refresh_tournament_standings` | Failed with `division:"Boys"` and without; retried after a 25 s pause — fails every time. |
| `create_house` | Failed twice, 12 s apart, with a valid payload (`name`, `color`, `colorName`). |
| `change_participant_house` | Failed twice, 12 s apart, for an existing participant and a valid house id. |

Note: `update_participant` **silently ignores** a `houseId` argument — so a participant still
cannot be moved between houses via MCP (gap A5 remains open in practice).

### 10.4 Uncertain / no-op — needs a look

| Tool | Observation |
|---|---|
| `delete_tournament_events` | Called 4 ways on the scratch tournament that had just had 152 events imported: `{tournamentId}` alone, `{eventIds:[…]}`, `{eventIdsToDelete:[…]}`, `{events:[…]}` — **every call returned "Deleted 0 events"**. Either the selection parameter name differs from all of these, or the tool is a no-op. Its parameter list needs documenting. |
| `delete_house` | Exists; only probed with a non-existent id (returned an error as expected). Not positively tested because `create_house` fails, so there is no throw-away house to delete. |
| `import_selected_templates_to_tournament` | Works but returns `[]`; the "selection" still has no setter/getter over MCP (gap A4 half-open). |

### 10.5 New observations

| # | Observation |
|---|---|
| **R2-1** | **An error response does not mean "nothing happened".** `list_all_participants` showed **3** `QaGoose SmokeTest` rows — the two `create_participant` calls that returned "An error occurred invoking…" in round 1 had in fact created records before the response died (429). Any agent that retries on error will duplicate. |
| **R2-2** | `get_participants_by_house` returns participants from **every tournament**, not just the active one (mix of "Test 25" and "Sports Day Test 2024"). There is no `tournamentId` filter. |
| **R2-3** | `get_public_dashboard_summary` returns `recentResults: []` even when the event and its results are published (`publish_event_results` + `set_event_publication` → `isPublished: true`). The admin summary for the same data lists 5 results. Confirm whether this is intended privacy behaviour or a filter bug. |
| **R2-4** | `get_server_info` reveals `mcpPermitLimitPerMinute: 30` — the rate limit is 30 req/min. Worth documenting in the tool catalogue, since the 429 is reported with the same generic error text as a real failure. |
| **R2-5** | `score_event` returns the scored registrations for an event — the response is the same projection as `list_event_registrations`, so the two are near-duplicates. |
| **R2-6** | `get_event_by_id` returns a lighter projection than the list version: no `label`, `pointSystem`, `participantMaxAge`, `participantLimit`, `maxParticipantsPerHouse`, `record`, `recordHolder`. |

### 10.6 Test data deliberately left in place (per instruction)

| Object | Id | Notes |
|---|---|---|
| Participant "QaGoose SmokeTest" | `1fa87d08…` | Test 25, house 1 (Beckford), age 14, Class 3; has `notes` and one result |
| Participant "QaGoose SmokeTest" | `d743a238…` | Test 25, house 1 — duplicate from round 1 |
| Result on event #2 (100m) | `234f2b7c…` | placement 3, 1.9 s, 6 pts, published |
| Event #2 publication | `e97a8070…` | `isPublished` set to **true**; results published |
| Event #3 record | `33fb2e8b…` | `record: 1.1`, `recordHolder: "QA Record Probe"` |
| House message (house 1) | `c5d9c79b…` | marked read |
| Tournament "QA Clone Source Probe" | `21bb2202…` | inactive, empty (created by `clone_tournament`) |
| Tournament "QA Smoke Test Tournament" | `e1f6ef09…` | inactive, 152 events (created by `create_tournament` + import) |
| User `qa.goose.round2@example.com` | `afd602cf…` | created by `create_user`, no roles |
| Roles | — | `Judge` was assigned to `elixomsms` then **removed again** — restored to original |

Deleted during the round: result `c11e488b…`, participant `3a56f6d3…`, and the round-1 test
objects (see §7).

---

## 11. Round 3 — operational walkthrough (2026-12-27 23:19 → 2026-12-28 00:39)

After the re-test, the same MCP surface was used for a full "run the meet" exercise on
**Test 25**: seeding, event assignment, class redistribution, scheduling, status
transitions, publishing and a capacity re-balance. This round is where most of the
remaining behavioural (as opposed to functional) defects showed up.

### 11.1 What was done

| # | Step | Calls | Result |
|---|---|---|---|
| 1 | **Seed participants** — 58 `create_participant` | 58 | Every house ≥ 10: Beckford 15, others 10 (65 total). Each intake 5 boys / 5 girls. |
| 2 | **First event entries** — 116 `add_participant_to_event` | 116 | 29 boys → 100m Boys #4 + Shot Put Boys #68; 29 girls → 100m Girls #78 + Shot Put Girls #147. |
| 3 | **Announcement** — `create_announcement` | 1 | id `50183165-8c87-4e2b-9f1c-5ef05ac87526`, Info / `general` / enabled. |
| 4 | **Redistribute event classes** — 117 `update_event` | 117 | Only `classGroupNumber` changed, mapped by existing `participantMaxAge`: **20→Class 1 · 18→Class 2 · 16→Class 3 · 14→Class 4 · 0→Open**. Result: C1 35 · C2 34 · C3 27 · C4 22 · Open 37. |
| 5 | **Schedule 10 events** — `update_event` + `scheduledTime` | 10 | 100m / 1500m across the classes, 23 Dec 09:00 → 10:45. |
| 6 | **Status spread** — 20 `update_event_status` | 20 | All 9 statuses exercised (Registering 3, Closed 2, CalledToMarshall 2, Marshalling 2, Marshalled 2, Scheduled 2, InProgress 2, Completed 2, Cancelled 3). |
| 7 | **Fill events 1–20** — 32 `add_participant_to_event` | 32 | 2 entrants on every one of #1–#20. |
| 8 | **Status walk** — 64 `update_event_status` | 64 | Events #3–#10 walked `Registering → Closed → CalledToMarshall → Marshalling → Marshalled → Scheduled → InProgress → Completed` (Cancelled excluded). |
| 9 | **Publish results** — `publish_event_results` on #3, #4 | 2 | Only #2, #3, #4 had results (#2 already published). |
| 10 | **Rebalance #4** — 19 `remove_participant_from_event` + 19 `add_participant_to_event` | 38 | #4: 31 → **12** entrants (kept Mark Purple 1st + John Purple 2nd results); 19 moved one-per-event to 19 empty class-matched events. |

### 11.2 Final state of "Test 25" (end of round 3)

| Metric | Value |
|---|---|
| Events | 155 (classes C1 35 · C2 34 · C3 27 · C4 22 · Open 37) |
| Participants | 65 |
| Results (incl. registrations) | 159 |
| Completed events | 10 (#2–#10, #77) |
| New records | 2 |
| Announcements | 3 (2 existing + 1 new) |
| Events with entrants | #1–#20 (2 each), #4 (12), #68 / #78 / #147 (29 each), plus 19 single-entrant events from step 10 |

Events granted an entrant in step 10: #21, #23, #24, #25, #26, #37, #38, #40, #43, #47,
#48, #49, #51, #54, #55, #59, #60, #62, #70.

### 11.3 New findings — round 3

| # | Finding | Severity |
|---|---|---|
| **R3-1** | **`add_participant_to_event` does not enforce eligibility.** `get_eligible_participants_for_event` returned `[]` for every Class 1 event (no Class 1 athletes exist), yet adding an *Open*-class athlete to those events succeeded. Class and gender rules are advisory at the lookup only. | Medium — data integrity; should the write reject or warn? |
| **R3-2** | **`update_event_status` accepts any transition.** Completed → Registering, InProgress → Registering, Closed → Marshalling all accepted. No state machine is enforced. | Medium — decide whether deliberate |
| **R3-3** | **`update_event_status` does not write to the event's `updates` feed.** After 64 transitions, event #3's `updates` still contains only an old "Results published for 100m" entry. The "Event status changed to …" entries in the data were created by the web UI, not by MCP. | Low/Medium — audit trail gap |
| **R3-4** | **`publish_event_results` publishes every result row for the event — including unscored registrations.** On #4 it flipped 2 scored results **and 29 zero-point registrations** (no placement, value "N/A") to `isPublished: true`. | Medium — public results view may list blank entries |
| **R3-5** | **`publish_event_results` leaves the event-level `isPublished` false.** Publishing the results does not make the event public; `set_event_publication` is a separate call (same behaviour observed on #2 earlier). | Low — undocumented coupling |
| **R3-6** | **Class 1 (classGroupNumber 1) is unreachable from age.** Its `maxParticipantAge` is `0` (treated as unset), so 17–19-year-olds fall to **Open**. Observed mapping: 17–19 → Open · 15–16 → Class 2 · 13–14 → Class 3 · ≤12 → Class 4. Consequence: the 35 Class 1 events created in step 4 have **no eligible athletes**. Fix candidate: `update_event_class_group(1, 19, "Class 1 - Participants aged 19 and under")`. | **High — blocks Class 1 entirely** |
| **R3-7** | **Parallel `create_participant` batches duplicate.** A batch of 10 in flight created 3 extra duplicate rows (Ricardo Bennett, Dwayne Higgins, Kareem Simms — since deleted). Same family as round-2 finding R2-1 (error/retry duplication). Writes are **not idempotent**. | Medium — serialise or de-dupe server-side |
| **R3-8** | **429 text finally seen explicitly**: `-32603: Transport send error … HTTP 429 Too Many Requests`. Confirms the 30/min (`get_server_info.mcpPermitLimitPerMinute`) limit; a 10-call parallel batch can trip it even when spread over a minute. `update_*` retries are safe (idempotent); `create_*` retries are **not**. | Info — document limit + retry guidance |
| **R3-9** | `update_event` / `update_event_status` responses return `"results": []` / `"updates": []` even for events that have them (e.g. #3 has 2 results). Only `get_event_by_id` hydrates the collections. | Low — confusing for clients |

### 11.4 Open items carried forward

1. **Class 1 unreachable** (R3-6) — still unfixed; 35 Class 1 events have no eligible participants.
2. **Eligibility not enforced on write** (R3-1) — Class 1 events were populated with Open-class 17–19-year-olds by hand.
3. **Publish semantics** (R3-4, R3-5) — #4's 29 unscored registrations are currently published; decide whether to unpublish or score them.
4. **Status transitions unvalidated / unlogged** (R3-2, R3-3).
5. **Duplicate-on-parallel-create** (R3-7).

### Appendix — method

- Every "fail" was re-run **alone, after a ~12 s pause**, and only recorded as a failure when it failed again. This was necessary because HTTP 429 is reported with the same message as a genuine error.
- Config-mutating tools were exercised with **identical values** (no-op writes) so nothing outside the active tournament could drift.
- Destructive tools were only ever pointed at objects created in this same session.
