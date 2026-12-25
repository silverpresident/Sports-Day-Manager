# Feature Verification Report — St Jago High School Sports Day (demo site)

**Round 4 — full audit with Administrator and House Leader credentials**

- **Site:** https://stjago-sportsday-demo-hvgvgsgbe4e0bsfz.eastus2-01.azurewebsites.net/
- **Rounds:** 1 (2026-12-24 12:29–13:25) · 2 (2026-12-24 14:39–15:50) · 3 (2026-12-25 09:20–09:45, public only) · **4 (this report): 2026-12-25 11:31–12:00 (America/New_York)**
- **Method:** HTTP-level testing (PowerShell + `System.Net.Http.HttpClient` with per-account cookie jars), HTML/JS/form inspection, route probing, live create/update/delete round-trips with cleanup. No GUI browser on the test machine, so anything purely client-side (SignalR push, responsive rendering, client-side table filters) is marked as such.
- **Accounts supplied for this round:**
  - `admin@local` / `Admin`
  - `houseleader@local` / `HouseLeader`
  - **⚠ Caution — both credentials resolve to the same *Administrator* account.** `/Account/Profile` shows display name **`admin`** for both sessions, both show the *Admin Dashboard* nav item, and both get 200 on `/Admin/Users`. Neither username appears in the Admin → Users list (7 users). So the "house leader" credential is not a non-admin leader.
  - To test genuine house-leader authorisation I created one temporary `HouseLeader`-role user through the Admin UI (`qa.leader.round4@example.com`, password known to the tester) and exercised the leader flows with it. It is now **disabled** (they cannot be deleted — see R9).
- **Database state at the start of round 4:** 2 tournaments — **Test 25** (23 Dec 2026, **Active**) and *Sports Day Test 2024* (27 Dec 2025, Inactive); 6 houses; **87 participants, but all 87 belong to the inactive Sports Day Test 2024** → the active tournament shows 0 participants; 0 events, 0 results, 0 records, 0 announcements; 154 event templates; 5 class groups; 7 users.
- **Site health during round 4:** ~110 requests, no 502s, no timeouts, no 5xx except the deterministic 500 on `/Admin/Results/Create` (R3). Warm page times 180–620 ms.
- **Checklist:** `feature-verification-checklist.md` (updated since round 3: 74 → **84 items**, 10 new ones covering dashboard wiring, leader display names, no-result standings, Identity UI removal, security headers, warm-response target and session persistence; all 84 are addressed in §4).

Legend: ✅ works · ⚠️ partial · ❌ broken · 🔒 not verifiable (blocked by another bug, missing data, environment, or needs a GUI browser)

---

## 0. Round-4 headline

| | Round 3 (public) | **Round 4 (full)** |
|---|---|---|
| Checklist items | 24 public only | **84 of 84** → **23 ✅ · 19 ⚠️ · 18 ❌ · 24 🔒** |
| Fixed since round 3 | — | **N3** (Identity UI/self-registration), **N7** (data contradictions), **N8** (tie standings), **N5** (leader identifier), AgeDate create/edit defect |
| Still open | N1, N2, N6, B9, B8 | **N1 (redirect loop), N6 (legacy scripts), B9 (CSP), B8 (data)** |
| New in round 4 | — | **R1 create actions fail · R2 stored XSS · R3 results 500 · R4 cache never invalidated** |
| Worst finding | — | **Almost nothing can be created: houses, participants, events, event templates and template imports all fail; result entry 500s** |

### Fixed / improved since round 3 — confirmed in round 4

| Item | Round 3 | **Round 4** |
|---|---|---|
| **N3** open self-registration + duplicate Identity UI | `/Identity/Account/{Login,Register,ForgotPassword,ResendEmailConfirmation,Logout,AccessDenied}` all 200 | **All 404.** Branded `/Account/Login` (with its own local `POST /Account/Login` form) is now the only auth surface |
| **N7** "87 participants vs 0 everywhere" | Participants listed publicly while every count said 0 | **Consistent again** — public pages are scoped to the active tournament, so they correctly show 0 (the 87 live in the inactive Sports Day Test 2024). Admin house details still shows unscoped 16/14/15/14/14/14 (R6) |
| **N8** every house "1st out of 6" | All 6 houses "1st" | **Fixed** — `/House/Details/*` now shows *"Overall Standing – No standings yet"*, division ranks `–` |
| **N5** leader identifier | `admin` / `qa.goose.20261224144241` | **Fixed** — Bell now shows **"House Leader"** (approved display name). Beckford shows `admin` (that user's display name). No GUIDs, usernames or e-mail addresses on public pages |
| AgeDate on tournament create/edit | Known defect (POST binding omitted `AgeDate`) | **Fixed** — create with `AgeDate=2010-01-01` persisted, edit to `2010-06-30` persisted and re-read from the edit form |
| Security headers | CSP missing | **CSP still missing** (B9), everything else present |
| Leader identifier in `_Announcements` partial | n/a | Legacy inline script located: it lives in the **announcements partial**, not the dashboard view (N6) |

### New findings in round 4

| ID | Title | Severity |
|----|-------|----------|
| **R1** | **Create actions fail**: Houses, Participants, Events, Event Templates and template import all end in a caught exception (`Error creating house.` / `An error occurred while adding the participant.` / `An error occurred while creating the event.` / `An error occurred while creating the template.` / `An error occurred while importing templates.`); the admin participant form fails **silently** | **Critical** |
| **R2** | **Stored XSS**: announcement bodies are rendered as Markdown **with raw HTML allowed** — `<script>alert(1)</script>` and `<a href="javascript:alert(2)">` are emitted verbatim on the public `/Announcement` page | **Critical** |
| **R3** | `/Admin/Results/Create` (the **Record Result** button) returns **HTTP 500** on every call, with or without events | High |
| **R4** | **Dashboard cache is never invalidated by mutations**: activating/deleting a tournament and creating/deleting announcements leave the public dashboard and `/Dashboard/Get*` partials stale until someone clicks **Refresh Cache**; the admin dashboard also shows a deleted tournament as "Active" | High |
| **R5** | `/Admin/Participants/Edit/{id}` just re-renders the participants list — participants cannot be edited | High |
| **R6** | Admin house details is wrong: always *"No house leaders assigned"* (public page shows the leader); counts are not tournament-scoped (16 participants / 2 results for Beckford while the active tournament has 0); the "Add Leader" form asks for a **raw `userId`** text box | Medium |
| **R7** | Admin events has **no status filter**; template filters are client-side only and the server ignores the filter query string (Total stays 154) | Medium |
| **R8** | An administrator **cannot select another house** in the leader portal — `POST /HouseLeader/Dashboard/Select houseId=4` → 302 `/HouseLeader` but the dashboard still shows Beckford | Medium |
| **R9** | **No user deletion**: `/Admin/Users/Delete/{id}` → 404; only *Disable* exists | Medium |
| **R10** | Both tournaments have `AgeDate = 0001-01-01` (unset) and the UI **cannot clear or set it to "none"** (empty value rejected: *"The value '' is invalid."*) → every age/class calculation is meaningless | Medium |
| **N6** | Legacy inline dashboard scripts still present → `ReferenceError: connection is not defined` + 404 `/Home/GetAnnouncements` every 2 min (now located inside the announcements partial) | Medium |
| **B9** | `Content-Security-Policy` still not sent on any page | Medium |
| **N1** | **House Leader portal redirect loop is STILL present** for a genuine registered leader: `/HouseLeader` ↔ `/HouseLeader/Dashboard/Select` | **Critical** |
| **R11** | Flash messages bleed: *"User qa.leader.round4 was disabled."* re-appears on unrelated pages for many requests (TempData not consumed); *"This action cannot be undone."* shows on create pages | Low |
| **R12** | `/HouseLeader/Dashboard/Unregister` shows contradictory copy: *"You are not registered as a house leader."* above *"You are about to unregister as house leader for Campbell"* | Low |
| **R13** | Registration is not discoverable: the NotAllowed page links only to Dashboard/Events/Participants (says "Contact your school administrator"); no link to `/HouseLeader/Dashboard/Register` | Low |
| **R14** | Class group data inconsistent: Class 1 Max Age **20** but description *"Class 1 - Participants aged 19 and under"* (page renders *"≤ 20 years"*) | Low |
| **R15** | The active tournament's **Deactivate** button is a no-op (`POST SetActive/{id}` on the already-active tournament leaves it Active) → the "no active tournament" state cannot be reached | Low |
| **B8** | Data: the 87 participants belong to the **inactive** tournament; active tournament has 0 participants / 0 events / 0 results / 0 records / 0 announcements | Env |
| **R16** | No password-change path exists anywhere (`/Account/Profile` only edits the display name) | Low |
| **N2** | 502 bursts: **none observed in round 4** (~110 requests). Round-2 evidence of sessions dying on restart still stands (checklist item CA8) | Info |

---

## 1. What works (verified with credentials in round 4)

### Authentication, roles and navigation

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 1 | Branded login is the only auth surface; Identity UI gone | ✅ | `/Identity/Account/{Login,Register,ForgotPassword,ResendEmailConfirmation,Logout,AccessDenied}` → **404**; `/Account/Login` 200 with both a Google external form and a local `POST /Account/Login` form (Email/Password/RememberMe/antiforgery) |
| 2 | Wrong password rejected with an inline message | ✅ | `POST /Account/Login` bad creds → 200 "Sign In" + *"Invalid login attempt"*; missing antiforgery token → 400 page |
| 3 | Successful sign-in redirects to the requested page | ✅ | `POST /Account/Login` → 302 `/Admin` (admin) and 302 `/HouseLeader` (HouseLeader-role user) |
| 4 | Role-gated navigation | ✅ | HouseLeader-role user: nav has *House Leader Portal*, **no `/Admin` link**; admin: both *Admin Dashboard* and *House Leader Dashboard*; anonymous: no Admin link (but does see *House Leader Portal* → 302 login) |
| 5 | Non-admin blocked from the whole Admin area | ✅ | `qa.leader.round4` (HouseLeader role) → **302 `/Account/AccessDenied?ReturnUrl=…`** for `/Admin`, `/Admin/Dashboard`, `/Admin/Users`, `/Admin/Tournaments`, `/Admin/Participants` |
| 6 | Anonymous protected routes | ✅ | 14/14 → 302 `/Account/Login?ReturnUrl=…`; 9/9 anonymous POSTs → Sign In page, nothing executed |
| 7 | Access-denied page | ✅ | `/Account/AccessDenied` 200 — *"You do not have permission to access this resource…"* |
| 8 | Antiforgery enforced on state-changing admin POSTs | ✅ | `POST /Admin/Houses/Create`, `/Admin/Tournaments/SetActive/{id}`, `/Admin/Users/Create` without token → **400** branded *"We couldn't process your request"* page |
| 9 | Display-name profile | ✅ | `/Account/Profile` edits *"the name shown in the navigation and on public house-leader pages"*; Bell's leader now renders as **"House Leader"** publicly |

### Admin area — what works

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 10 | Admin dashboard | ✅ | *"Active: Test 25 · Tournaments 2 · Events 0 · Participants 0 Registered athletes · Results 0 · Announcements 0 · Houses 6 · Active Tournament Progress: Completed 0/0, In Progress 0, Scheduled 0, New Records 0"* + Quick Actions (New Tournament, Add Event, Import Events, New Announcement, Publish Points Standing, View Public Site) + Recent Updates/Recent Results |
| 11 | Refresh cache | ✅ | `POST /Admin/Dashboard/RefreshCache` → *"Dashboard cache has been refreshed."* and the stale data disappears |
| 12 | Tournaments: list / view / create / edit / delete | ✅ | Created `QA Tournament 20261225` (AgeDate 2010-01-01) → appeared in list + Details (Age Date *Friday, January 1, 2010*) → edited name + AgeDate 2010-06-30 → persisted → deleted → gone. `Sports Day Test 2024` (Inactive) and `Test 25` (Active) listed correctly; delete confirmation modal names the tournament and warns about cascading deletes |
| 13 | Tournament activation switches the active tournament | ⚠️ | `SetActive/{id}` → the public `/Result` heading and the House Leader dashboard immediately show the new tournament, **but** the public `/` dashboard and the admin dashboard keep the old name until **Refresh Cache** is pressed (R4) |
| 14 | Publish points standing with no results | ✅ | *"No results found for this tournament."* — no announcement created (verified on both a temp tournament and Test 25) |
| 15 | Houses: list / view / edit | ✅ | `/Admin/Houses` lists 6 houses (id, participants, results, colour); Details page renders overview/statistics/participants; `POST /Admin/Houses/Edit/6` → *"House Wortley updated successfully."*; `/Admin/Houses/Delete/999` → 404 (no crash) |
| 16 | Participant list filters (tournament + house) | ✅ | All = **87**; `houseId=2` = **14**; `tournamentId=05e6e7bb…&houseId=1` = **16**; `tournamentId=8d5fcbdc…(Test 25)` = **0** — all correct |
| 17 | Announcements: list / create / edit / enable-disable / delete | ✅ | Created 3 announcements (Body + Priority + IsEnabled) → visible on `/Announcement` (*"Showing 3 active announcements"*, priority badge, timestamp) → disabling one removed it (*"Showing 2 …"*) → deleting all returned to *"No Active Announcements"*. Form correctly exposes only Priority / Expires At / Body / Enable (no phantom Title field) |
| 18 | Markdown rendering | ⚠️ | `**bold**` → `<strong>`, `` `code` `` → `<code>`, `# heading` → `<h2>` all render — **but raw HTML and `javascript:` links are not sanitised (R2)** |
| 19 | Event templates: list / filter UI / edit / activate | ✅ (partial) | 154 templates (152 active), filter controls for Class/Gender/Category present; `POST /Admin/EventTemplates/Edit/{guid}` → *"Event template '100m' updated successfully."*; `IsActive` toggle present |
| 20 | Class groups: list / edit | ✅ | `/Admin/EventClassGroups` lists 5 groups (Open no limit, Class 1 ≤20, Class 2 ≤16, Class 3 ≤14, Class 4 ≤12) with last-updated by/date; `POST …/Edit/1` → *"Class group updated successfully."* |
| 21 | Users: list / create / edit / disable | ✅ | Created `qa.leader.round4` (HouseLeader role) → *"User qa.leader.round4 was created."*; edit page exposes UserName/Email/NewPassword/roles (Administrator, Announcer, HouseLeader, Judge, Scorekeeper, Viewer); `POST /Admin/Users/Disable/{id}` → *"User qa.leader.round4 was disabled."* |
| 22 | Validation feedback on invalid input | ✅ | Empty house → *"The Name field is required. / Color / ColorName"*; empty participant → *"FirstName/LastName required"*, *"The value '' is invalid."*; empty announcement → *"The Body field is required."*; values are retained on the form |
| 23 | Developer page unavailable in this (non-Development) environment | ✅ | `/Developer`, `/Developer/Index`, `/Admin/Developer`, `/Admin/DevTools`, `/Admin/TestData` → **404** for admin and anonymous; no nav link |
| 24 | Class groups actually live under `/Admin/EventClassGroups` | ✅ info | Admin nav: Events, Results, Announcements, Users, Entities ▸ Tournaments / Houses / Templates / Event Classes / Participants |

### House Leader area — what works

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 25 | A non-admin user can register as a house leader by choosing a house | ✅ | `qa.leader.round4`: `/HouseLeader` → 302 `/HouseLeader/Dashboard/Select` → 302 `/HouseLeader/Dashboard/Register` → form with `houseId` select (1–6) → `POST houseId=3` → 302 `/HouseLeader/Dashboard/Select`; the registration persisted (later `/HouseLeader/Dashboard/Register` → 302 `/HouseLeader`, and the Unregister page named **Campbell**) |
| 26 | A user already registered as a leader is not registered twice | ✅ | After registration `GET /HouseLeader/Dashboard/Register` → **302 `/HouseLeader`** |
| 27 | Unregister | ✅ | `/HouseLeader/Dashboard/Unregister` renders a confirmation naming the house; `POST` removes it → `/HouseLeader/Dashboard/NotAllowed` (200) and `/HouseLeader/Dashboard/Register` is available again |
| 28 | House Leader dashboard (when reachable) | ⚠️ | As the admin account: *"Beckford House Dashboard · Active Tournament: Test 25 · 23 Dec – 23 Dec 2026 · 0 Participants · 0 Total Points · 0 Events Entered · 0 Total Events"* + Quick Actions (Add Participant / View All Participants / View Events) + Recent Participants (*"No participants registered yet…"*) — house, tournament and counters render; no participant list or event content because there is no data |
| 29 | Leader-scoped participant list / events pages render | ⚠️ | `/HouseLeader/Participants` 200 (house name, *"Tournament: Test 25 | Total Participants: 0 | Total Points: 0"*); `/HouseLeader/Events` 200 (*"Total Events: 0 | Events with … 0"*); `/HouseLeader/Participants/Add` 200 (form with prefixed fields) |
| 30 | Leader registration is house-scoped at the form level | ✅ | `Participants/Add` posts `Participant.HouseId` + `Participant.TournamentId` as **hidden** fields fixed to the leader's house (1) and the active tournament |

### Public area — re-verified in round 4

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 31 | All 8 public pages 200, correct titles, 180–620 ms warm | ✅ | `/` 19592 B (508 ms), `/House` 17298, `/Event` 16149 (199 ms), `/Result` 16647 (319 ms), `/Record` 16880, `/Announcement` 10309, `/Update` 16242, `/Dashboard/Privacy` 11832 |
| 32 | 404 page for missing/unknown items | ✅ | 23/23 probes → 404, 8632 B branded *"Page Not Found"* page, no internal detail |
| 33 | Houses list + house details | ✅ | 6 houses with *View Details / Members / Results*; details show *"Overall Standing – No standings yet"*, division ranks `–`, leaders, overall leaderboard, *"Event Results – 0 events"* |
| 34 | House participant and results pages agree with each other and the dashboard | ✅ | Both report 0 members for the active tournament; dashboard *"0 Athletes"* — consistent (no data) |
| 35 | Leader names on public pages use the display name | ✅ | House 1 `admin`, House 2 **`House Leader`**, houses 3–6 *"No house leaders assigned"*; no GUIDs/usernames/e-mails |
| 36 | No scored results → no ranking shown | ✅ | *"Overall Standing – No standings yet"* |
| 37 | Public refresh partials + SignalR negotiate | ✅ | `/Dashboard/GetAnnouncements` 200/720 B, `/Dashboard/GetUpdates` 200/3054 B, `/Dashboard/GetLeaderboard` 200/492 B; `POST /SportsHub/negotiate` 200/316 B |
| 38 | Announcements appear on the public pages | ✅ | `/Announcement` and the dashboard partial both rendered the created announcements with priority badge and timestamp; disabled ones disappeared |
| 39 | http→https, HSTS, nosniff, X-Frame-Options, Referrer-Policy, Permissions-Policy | ✅ | 301 → https; `Strict-Transport-Security: max-age=2592000`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), geolocation=(), microphone=()` |
| 40 | `Content-Security-Policy` | ❌ | Absent on every page (B9) |

---

## 2. What does not work (bugs open after round 4)

| ID | Title | Severity | Area |
|----|-------|----------|------|
| **R1** | House / Participant / Event / Event-Template creation and template import all fail with a caught exception (admin participant create fails silently) | **Critical** | Data pipeline |
| **R2** | Stored XSS in announcement Markdown (raw HTML + `javascript:` URLs) | **Critical** | Security |
| **N1** | Registered House Leader hits an infinite redirect loop (`/HouseLeader` ↔ `/HouseLeader/Dashboard/Select`) — portal unusable | **Critical** | House Leader |
| **R3** | `/Admin/Results/Create` → HTTP 500 (Record Result button dead) | High | Results |
| **R4** | Dashboard cache never invalidated by tournament/announcement mutations (stale public dashboard, stale partials, stale admin dashboard, deleted tournament shown as active) | High | Caching |
| **R5** | `/Admin/Participants/Edit/{id}` renders the list instead of an edit form | High | Participants |
| **R6** | Admin house details: leader list always empty (contradicts the public page), counts not tournament-scoped, "Add Leader" requires a raw `userId` | Medium | Houses |
| **R7** | Admin events has no status filter; template filters ignored server-side (client-side only) | Medium | Admin UI |
| **R8** | Admin cannot switch the house in the Leader portal | Medium | House Leader |
| **R9** | No user deletion (only Disable; `/Admin/Users/Delete/{id}` → 404) | Medium | Users |
| **R10** | `AgeDate` unset (0001-01-01) on both tournaments and cannot be cleared in the UI | Medium | Data / Tournaments |
| **N6** | Legacy inline SignalR scripts + 404 `/Home/GetAnnouncements` polling every 2 min (source: announcements partial) | Medium | Public dashboard |
| **B9** | `Content-Security-Policy` header absent | Medium | Security headers |
| **R11** | Flash messages bleed across unrelated pages (TempData not consumed) | Low | UX |
| **R12** | Unregister page shows contradictory status text | Low | House Leader |
| **R13** | NotAllowed page has no link to the registration page | Low | House Leader |
| **R14** | Class group 1: Max Age 20 vs description "aged 19 and under" | Low | Data |
| **R15** | "Deactivate tournament" button is a no-op; the no-active-tournament state cannot be reached | Low | Tournaments |
| **R16** | No password-change path | Low | Account |
| **B8** | 87 participants belong to the inactive tournament; active tournament has no events/results/records/announcements | Info / Env | Data |
| **N2** | 502 bursts — none this round; round-2 session loss on restart not retested | Info | Stability |

---

## 3. Bug details

### R1 — Create actions fail across four entities (Critical)

**Observed (every payload tried, 2026-12-25 11:40–11:55):**

| Action | URL | Response |
|---|---|---|
| Create house | `POST /Admin/Houses/Create` | 200 re-render, *"Please correct the following errors: **Error creating house.**"* — tried `Name/ColorName/Color/LogoUrl`, with and without `Id`, colour `#008080` and `Teal`, and after copying house 1's exact field set |
| Create participant (admin) | `POST /Admin/Participants/Create` | 200 re-render of the form with **all `field-validation-valid` (no message at all)**, no redirect, nothing created. Tried Test 25 and Sports Day Test 2024; Boys/Girls; with/without Notes; DateOfBirth 2012-05-01 / 2014-01-01; with `AgeDate` set and unset; after `RefreshCache` |
| Add participant (House Leader) | `POST /HouseLeader/Participants/Add` | 200, *"**An error occurred while adding the participant.** Please try again."* (tried both raw and `Participant.*`-prefixed field names; the prefixed names bind correctly — the validation errors disappear — and the save still fails) |
| Create event | `POST /Admin/Events/Create` | 200, *"**An error occurred while creating the event.**"* (full payload incl. TournamentId, DivisionId, ClassGroupNumber, Category=Track, Type=Speed, PointSystem) |
| Create event template | `POST /Admin/EventTemplates/Create` | 200, *"**An error occurred while creating the template.**"* |
| Import templates | `POST /Admin/EventTemplates/ImportSelected` (1 template) | 200, *"**An error occurred while importing templates.**"* |

**What does work in the same session:** creating a **tournament**, creating a **user**, creating/editing/deleting an **announcement**, and **updating** existing houses, templates and class groups. So writes are not globally blocked.

**Pattern:** every failing entity is one the app inserts with an **integer identity primary key** (House, Participant, Event, EventTemplate) — the working ones are `Tournament` and `Announcement` (GUID) and Identity users (string). That points at the insert path for the int-keyed tables, e.g.:
- the `Id` column in the deployed database is missing `IDENTITY` (or EF is configured `ValueGeneratedNever`), so EF sends `Id = 0` explicitly → `SqlException: Cannot insert explicit value for identity column`;
- or a `NOT NULL` column has no default (e.g. `Participant.ClassGroupId`/`Age`, `Event.ScheduledTime`), and the entity's save throws.

**How to confirm:** the exceptions are already being caught in the controllers, so they are in the logs — App Service → Log stream / Application Insights → Exceptions / `dbo.__EFMigrationsHistory` vs `sys.columns`:

```sql
SELECT t.name AS TableName, c.name AS ColumnName, c.is_identity
FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id
WHERE c.name = 'Id' AND t.name IN ('Houses','Participants','Events','EventTemplates','Tournaments','Announcements');
```

If `is_identity = 0` for any of Houses/Participants/Events/EventTemplates (while Tournaments/Announcements are 1), that is the bug — fix the migration (drop the `DatabaseGeneratedOption.None`, or regenerate the tables), then re-run this report's §3 R1 list.

**Also fix the admin participant handler:** it swallows the failure with no message — it should surface the same error the House Leader page does (or better, a ModelState error with the exception logged).

**Impact:** with houses, participants, events and templates impossible to create, no scored event, result, record or standings can exist. 18 checklist items fail directly and 24 more cannot be exercised.

---

### R2 — Stored XSS in announcement Markdown (Critical)

1. `POST /Admin/Announcements/Create` with `Body = 'XSS-TEST <script>alert(1)</script> **bold** [link](javascript:alert(2))'`.
2. `GET /Announcement` (anonymous) returned, verbatim:

```html
XSS-TEST <script>alert(1)</script> <strong>bold</strong> <a href="javascript:alert(2)">link</a>
```

`contains raw <script>alert(1) in HTML: True`, `contains escaped &lt;script&gt;: False`.

The same body is rendered inside `/Dashboard/GetAnnouncements` (injected into `#announcements` on the public dashboard). The Markdown pipeline (looks like Markdig with advanced extensions) is emitting **raw HTML passthrough** and **unsanitised link schemes**.

**Impact:** anyone with access to announcements (Administrator, and the *Announcer* role exists) can run arbitrary JavaScript in every visitor's browser on a public page. That is a full XSS on the public site, and with `style-src 'unsafe-inline'`/no CSP currently (B9) there is nothing to blunt it.

**Fix:** render with HTML disabled and/or sanitise the output — e.g. `new MarkdownPipelineBuilder().DisableHtml().Build()` plus a sanitiser (Ganss.Xss / HtmlSanitizer) with an allow-list, and reject `javascript:`/`data:` link targets. Better still, do the conversion once at write time and store sanitised HTML. Add a unit test that `<script>` and `[x](javascript:…)` come out inert. The same pipeline is used by the announcement **preview** so fix it there too.

---

### N1 — House Leader redirect loop for a registered leader (Critical, still open)

Re-confirmed with a genuine non-admin, HouseLeader-role user (`qa.leader.round4`), registered for **Campbell**:

```
hop 0: GET /HouseLeader                     -> 302 /HouseLeader/Dashboard/Select
hop 1: GET /HouseLeader/Dashboard/Select   -> 302 /HouseLeader
hop 2: GET /HouseLeader                     -> 302 /HouseLeader/Dashboard/Select
hop 3: GET /HouseLeader/Dashboard/Select   -> 302 /HouseLeader        (loop continues indefinitely)
```

- The loop starts the moment the user **is** registered. Before registration the chain is healthy: `/HouseLeader` → `/HouseLeader/Dashboard/Select` → `/HouseLeader/Dashboard/Register` (200 form).
- While looping, every other portal URL is also redirected to the Select page: `/HouseLeader/Participants`, `/HouseLeader/Events`, `/HouseLeader/Participants/Add` → 302 `/HouseLeader/Dashboard/Select` → loop.
- The only portal page that still answers is `/HouseLeader/Dashboard/Unregister` (200) — which is how the tester recovered.
- No 502s this time (the site stayed healthy through ~30 loop hops), unlike round 2 where the loop was followed by site-wide 502s.

**Why the admin account hides it:** admins get the *House Leader Dashboard* of the house they are registered to (Beckford) — the `/HouseLeader` route never sends them to Select. That is why the supplied `houseleader@local` (which is really the admin) appears to work, and why this bug survived the redeploy.

**Fix direction:** `/HouseLeader/Dashboard/Select` should **render the select form** for any user (it already does when nothing is selected) instead of redirecting when a house is set, and `/HouseLeader` should pick the house from the leader assignment (or the stored selection) rather than bouncing. Also auto-select when the user has exactly one permitted house, and add a `returnUrl` guard so the two redirects can never bounce. Then re-test with a HouseLeader-role user.

---

### R3 — `/Admin/Results/Create` returns HTTP 500 (High)

`GET /Admin/Results/Create` (the target of the **Record Result** button on `/Admin/Results`, which is the only entry point) → **500** with the branded *"We couldn't process your request"* page (8707 B). Tried: plain, `?eventId=1`, `?eventId=0`, `/Admin/Results/Create/1`. Same 500 with events absent and with an event supposedly created (no event could be created, see R1). `GET /Admin/Results/Details/1` and `/Edit/1` → 404 (no result row exists).

**Likely cause:** the action takes an `eventId`/tournament parameter and dereferences it without a null check (no events in the active tournament), or it queries `Results` for an event id that is null/0. **Fix:** make the GET tolerate "no event yet" (render an empty state or an event picker), return 400 for a missing/invalid `eventId` rather than throwing, and log. The 500 page itself is fine (no stack trace leaked) but the button being permanently dead makes the result pipeline untestable.

---

### R4 — Dashboard cache is never invalidated by mutations (High)

Sequence (2026-12-25, admin session):

1. Created tournament `QA Active Test` → `POST /Admin/Tournaments/SetActive/{id}` → the tournament list showed it **Active**, `/Result` (uncached) showed *"Event results from QA Active Test"*, and the House Leader dashboard showed *"Active Tournament: QA Active Test"*.
2. **But** `GET /` (public dashboard) still showed *"Test 25 · 0/0 Events Complete"*, and `/Admin` still showed *"Active: Test 25"*.
3. Pressing **Refresh Cache** immediately fixed the public dashboard → *"QA Active Test · Sunday, December 27, 2026"*.
4. Restoring Test 25 as active left the admin dashboard reporting *"Active: QA Active"* (deleted by then) and the public dashboard *"QA Active Test"* until Refresh Cache again.
5. Same behaviour for announcements: after deleting all 3 announcements, `/Announcement` correctly said *"No Active Announcements"* but `/Dashboard/GetAnnouncements` **still returned the deleted announcement** (len 1285) until Refresh Cache (then 720 B with *"No active announcements"*).

**Impact:** the whole "live" story (admin dashboard, public dashboard, `Get*` partials) is served from a cache that only a human clicking *Refresh Cache* clears. Announcing, scoring or activating anything will not appear on the public dashboard.

**Fix:** call the same eviction used by `Dashboard/RefreshCache` from every write path that touches dashboard data (`Tournaments: SetActive/Create/Edit/Delete/PublishPointsStanding`, `Announcements: Create/Edit/Delete`, `Results`, `Events`, `Participants`), or drop the cache and rely on SignalR pushes. While in there: make `RefreshCache` also bust the `/Dashboard/Get*` partial cache, and re-read the summary after `SetActive`.

---

### R5 — Participant edit is a dead link (High)

`/Admin/Participants` renders an *Edit* link per row, e.g. `/Admin/Participants/Edit/26`. Requesting it returns **200 with the Participants list page** (title *"Participants - Admin - …"*, the filter form and the 87-row table) instead of an edit form. Tried with two ids. So there is **no way to edit a participant** from the admin UI (the House Leader equivalent can't be reached at all because of N1).

**Fix:** check the `Edit` action/route (`[HttpGet] Edit(int id)` returning `View(participant)`; make sure the `Edit` view exists and the route is not shadowed by the default `/Admin/Participants` index route) — and log a warning if the participant id is not found rather than falling through to the list.

---

### R6 — Admin house details contradicts the public house page (Medium)

| House | `/Admin/Houses/Details/{id}` says | `/House/Details/{id}` (anonymous) says | Admin counts |
|---|---|---|---|
| 1 Beckford | *House Leaders:* **No house leaders assigned** | **admin** | 16 participants / 2 results |
| 2 Bell | **No house leaders assigned** | **House Leader** | 14 / 0 |
| 3–6 | No house leaders assigned | No house leaders assigned | 15/2, 14/2, 14/0, 14/0 |

- The admin page's leader list is empty for every house, including the two with public leaders → it queries a different relation (or `Include`s the wrong navigation). Same for `/Admin/Houses/Events/1`.
- The counts are **not scoped to the active tournament** (Beckford 16 participants while the active Test 25 has 0) → misleading in admin, and inconsistent with the public pages that are correctly scoped.
- `/Admin/Houses/AddLeader/1` is a form with a **free-text `userId`** input — the admin has to paste a GUID. Use the users dropdown (UserManager list) like the rest of the admin UI, and list/remove the current leader next to it. (Checklist item AH3 could not be fully verified because the existing assignments are not listed.)

---

### R7 — Admin events has no status filter; template filters are client-side (Medium)

- `/Admin/Events` text is only *"Events · Manage events for Test 25 · New Event"* — **no filter control** (1 input on the page). `?status=upcoming|completed|all` all return 200 with the same page. `/Admin/Results` has no filter either.
- `/Admin/EventTemplates` has Class/Gender/Category selects plus Filter/Clear, and the row counts **do not change** for `?classGroup=1`, `?gender=Girls`, `?category=Field`, or all three combined: 157 rows / *"154 Total Templates"* / 1 132 195 bytes every time. There is an inline `<script>` on that page (9 `filter` references, no `data-class` attributes) so it is presumably filtering rows client-side. Server-side filter parameters are ignored.

**Fix:** implement the status filter in the `Events` controller/view (and the Results list), and either wire the template filters server-side or document that they are client-side (they cannot be verified without a browser — add a data attribute like `data-class`/`data-gender` so a reviewer can check the markup).

---

### R8 — An administrator cannot select another house (Medium)

`POST /HouseLeader/Dashboard/Select` with `houseId=4` as the admin account → **302 `/HouseLeader`**, but the dashboard still says *"Beckford House Dashboard"* (and again after `houseId=1`). The house is resolved from the leader assignment, so the select action has no effect for anyone who already has an assignment — including an administrator, who is supposed to be able to view any house. `/HouseLeader/Dashboard/Select` itself renders the form (200) for admins, so the UI invites the action and then ignores it.

**Fix:** honour the selection for Administrators (store it in session/claim, don't gate on a leader assignment), and make the Select POST redirect only when the selection actually changed.

---

### R9 — Users can only be disabled (Medium)

`/Admin/Users` has per-row *Edit* and *Disable* forms (`POST /Admin/Users/Disable/{id}` → *"User … was disabled."*). There is **no Delete form**, and `POST /Admin/Users/Delete/{id}` → **404**. Combined with no purge path, at least two stale test accounts remain in the demo (`qa.goose.20261224…`, `qa.goose.20261224144241`, plus the one I added). **Fix:** add a Delete action (with the usual protection against deleting yourself / the last administrator), or a documented "remove test accounts" tool.

---

### R10 — Both tournaments have `AgeDate = 0001-01-01` and it cannot be cleared (Medium)

- Edit form: `AgeDate [date] = 0001-01-01` for **Test 25** and **Sports Day Test 2024** (the Details page renders *"Age Date Monday, January 1, 0001"*).
- Posting `AgeDate=` (empty) → *"The value '' is invalid."* and the save is rejected; posting `0001-01-01` is accepted. So the only way in or out is a real date.
- Consequence: "Age is calculated from the tournament age date" cannot produce a sensible value for any participant; any age/class-group logic that subtracts the AgeDate is off by ~2025 years.

**Fix:** make `AgeDate` nullable (and treat null as "use the tournament date or today"), or validate on create that `AgeDate` is a real date. Then backfill both existing tournaments.

*(Note: I temporarily set Test 25's AgeDate to 2026-01-01 to test participant creation and restored it to 0001-01-01 afterwards — see §5.)*

---

### N6 — Legacy inline dashboard scripts, now traced to the announcements partial (Medium)

The served `GET /` still contains 4 inline script blocks: the Application Insights bootstrap plus three legacy ones:

```js
setInterval(function() { $.get('/Home/GetAnnouncements', function(data) { $('#announcements').html(data); }); }, 120000);
connection.on("ReceiveAnnouncement", function () { $.get('/Home/GetAnnouncements', …); });
connection.on("ReceiveEventUpdate", function (eventName, status) { … });
connection.on("ReceiveResult", function () { $.get('/Home/GetLeaderboard', function(data) { $('.list-group').html(data); }); });
```

Counts on the page: `HubConnectionBuilder` = 0, `connection.` = **4**, `/Home/Get` = **3**, `setInterval` = 1, `dashboard.js` = 1. `/Home/GetAnnouncements` and `/Home/GetLeaderboard` are 404.

**New in round 4:** the `GET /Dashboard/GetAnnouncements` **partial** itself contains `/Home/Get` and `connection.on` (`partial contains '/Home/Get': True`, `'connection.on': True`), including the `<script> // Auto-refresh announcements every 2 minutes …`. So the legacy markup lives in the **announcements partial** (plus the dashboard's own blocks) and gets re-injected every time the partial is refreshed. Because `dashboard.js` keeps its `connection` inside an IIFE, every inline `connection.on(...)` throws `ReferenceError: connection is not defined`.

**Fix:** delete the legacy blocks from the announcements partial and the dashboard view; keep only `/js/dashboard.js`. Then the checklist item *"The dashboard renders only the current dashboard.js wiring"* will pass.

---

### B9 — `Content-Security-Policy` still missing (Medium)

Every response checked (`/`, `/House`, `/Event`, `/Result`, `/Record`, `/Announcement`, `/Update`, `/Dashboard/Privacy`, `/Account/Login`, 404 page, admin pages) carries `Strict-Transport-Security: max-age=2592000`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), geolocation=(), microphone=()` — and **no CSP** (verified with `curl -D -` as well as the harness). The value that was present in round 2 was:

```
default-src 'self'; base-uri 'self'; object-src 'none'; frame-ancestors 'none'; form-action 'self';
img-src 'self' data: https:; style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net;
script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com;
connect-src 'self' https: wss:.
```

**Fix:** restore it (it also mitigates R2 while the sanitiser is being written — though `unsafe-inline` would have to go for that to really help).

---

### R11 — Flash messages bleed across pages (Low)

*"User qa.leader.round4 was disabled."* re-appeared as the alert on `/Admin/Houses/Details/1`, `/Admin/Houses/Events/1`, `/Admin/Participants`, the tournament-edit POST, `SetActive`, and `RefreshCache` — many requests after the action. Likewise *"This action cannot be undone."* appears on the announcement create pages. Cause: the success message is put into TempData/Session and never consumed (or `TempData.Peek`). **Fix:** read-and-clear (assign `TempData["…"]` to a local without re-setting), and don't map the delete-modal text into the alert renderer.

---

### R12 / R13 — House Leader copy & discoverability (Low)

- `/HouseLeader/Dashboard/Unregister` renders **both** *"You are not registered as a house leader."* and *"You are about to unregister as house leader for **Campbell**. Are you sure…"* on the same page — the first is a stale TempData banner.
- `/HouseLeader/Dashboard/NotAllowed` links only to `/HouseLeader`, `/HouseLeader/Events`, `/HouseLeader/Participants` and says *"Contact your school administrator"*; it does **not** link to `/HouseLeader/Dashboard/Register`, which is the page that actually works. A leader can only find it through the redirect chain.

---

### R14 / R15 / R16 — small ones

- **R14** Class group 1: `Max Age = 20`, description *"Class 1 - Participants aged 19 and under"*; the list renders *"≤ 20 years"*. One of the two is wrong.
- **R15** The **Deactivate tournament** button (pause icon on the active row) posts `SetActive/{sameId}` and leaves the tournament Active — there is no way to have no active tournament, so the "absence of an active tournament" checklist item cannot be exercised.
- **R16** There is no password change/forgot-password page anywhere (`/Account/Profile` only edits the display name; `/Identity/Account/*` is gone). The checklist's *"password-change paths"* has nothing to test.

---

### B8 — Data still blocks most scoring-related checks (Info / Env)

Active tournament **Test 25** has 0 participants, 0 events, 0 results, 0 records, 0 announcements; the 87 seeded participants all belong to the **inactive** Sports Day Test 2024 (which also has 2 results for Beckford per the admin house page). Because R1 blocks creating anything in the active tournament, nothing can be seeded through the UI either.

**Suggested data seed for the next round** (either fix R1 and use the UI, or seed via SQL): activate a tournament, add ~10 participants per house with a valid `AgeDate`, import/define 4–6 events (one unscored, one with a per-house limit, one with a record), record 2–3 results/records, publish a standings announcement, and add one announcement.

---

## 4. Checklist item-by-item status (84 items)

### House Leader area — Access and dashboard (8)

| Item | Status | Notes |
|---|---|---|
| Register as a house leader by selecting a house | ✅ | `qa.leader.round4` → select house 3 → persisted (Campbell) |
| Already-registered leader not registered twice | ✅ | `GET /HouseLeader/Dashboard/Register` → 302 `/HouseLeader` |
| A user can select the house they are permitted to manage; an administrator can select any house | ❌ | **N1** loop for the leader; **R8** admin selection has no effect |
| Selecting a house completes without a redirect loop, and the selected house remains available on the next request | ❌ | **N1** — `/HouseLeader` → `/HouseLeader/Dashboard/Select` → `/HouseLeader` → … |
| A user without a house-leader assignment sees the not-allowed/registration path | ⚠️ | Registration path works via the redirect chain, but `NotAllowed` is not linked anywhere and has no Register link (R13) |
| Dashboard shows selected house, active tournament, participant list, participant total, points, event total, events with registrations | ⚠️ | House + tournament + 4 counters + quick actions render; lists/events empty (no data) |
| Dashboard handles absence of an active tournament | 🔒 | State unreachable — the "Deactivate" button is a no-op (R15) |
| Leader can unregister and portal denies until a valid house is selected | ✅ | Unregister → NotAllowed → Register available again |

### House Leader area — Participant management (7)

| Item | Status | Notes |
|---|---|---|
| List contains only the selected house's participants in the active tournament, correctly ordered | ⚠️ | Page is house-scoped and empty (0); ordering cannot be judged |
| A leader can add a participant … assigned to the selected house and active tournament | ❌ | **R1** — *"An error occurred while adding the participant."* (hidden HouseId/TournamentId are correct) |
| Age is calculated from the tournament age date when a participant is added | ❌ | Cannot add; `AgeDate` is 0001-01-01 anyway (R10) |
| Leader can edit their participant and the recalculated age is shown | ❌ | Cannot create, cannot reach the portal (N1), and the admin edit link is dead (R5) |
| Delete confirmation and delete | 🔒 | No participant to delete; creation broken |
| Invalid/missing values remain on the form with validation feedback | ✅ | *"The FirstName field is required."* etc., values retained (verified on both admin and leader forms) |
| Requests for another house's participant cannot view/edit/delete | 🔒 | Cannot reach the portal (N1) and cannot create participants to test with |

### House Leader area — Event registrations (9)

| Item | Status | Notes |
|---|---|---|
| Event list shows active-tournament events, house registration count, total count, registered participants | ❌ | `/HouseLeader/Events` renders *"No events available for this tournament"* — events cannot be created (R1) |
| Event details show the selected event and the house's registrations | 🔒 | No events |
| Registration screen separates eligible from already-registered participants | 🔒 | No events / no participants |
| Leader can register an eligible participant, counts update | 🔒 | No events / no participants |
| Duplicate registration prevented | 🔒 | No events / no participants |
| Registration of another house's participant prevented | 🔒 | No events / no participants |
| Per-house participant limit enforced | 🔒 | No events |
| Leader can unregister; another house's registration cannot be removed | 🔒 | No events |
| Eligibility respects division and class group (incl. open/open edge cases) | 🔒 | No events / no participants |

### Admin area — Dashboard and tournaments (7)

| Item | Status | Notes |
|---|---|---|
| Dashboard shows counts for tournaments, events, participants, results, announcements, houses + active tournament + recent activity | ✅ | *"Active: Test 25 · Tournaments 2 · Events 0 · Participants 0 · Results 0 · Announcements 0 · Houses 6"* + progress + recent sections |
| Refresh cache updates dashboard data without an error | ✅ | *"Dashboard cache has been refreshed."* |
| List, create, view, edit, delete tournaments | ✅ | Full round-trip on `QA Tournament 20261225` and `QA Active Test` (deleted afterwards) |
| Activating a tournament makes it active for the House Leader and public areas; switching updates those views | ⚠️ | Leader dashboard + `/Result` update immediately; public `/` and the admin dashboard need **Refresh Cache** (R4) |
| Publishing points standings creates the standings announcement, refreshes summaries, visible publicly | 🔒 | No results exist to publish (R1/R3) |
| Publishing with no placed results shows the expected message and creates no misleading announcement | ✅ | *"No results found for this tournament."* |
| Tournament age date survives create and edit, then supports correct age calculations | ⚠️ | Persists on create and edit ✅ (the known defect is fixed); age calculation unverifiable (R1/R10) |

### Admin area — Houses, leaders, and participants (5)

| Item | Status | Notes |
|---|---|---|
| List, create, view, edit, delete houses | ❌ | Create fails (R1); list/view/edit work; delete verified only negatively (404 on a missing id) |
| House details and house-event views show the expected related data | ⚠️ | Pages render, but leaders always "none" and counts are not tournament-scoped (R6) |
| Add a user as a house leader and remove a house-leader assignment | ⚠️ | `AddLeader` exists but needs a raw `userId`; current leaders are never listed, so removal can't be evaluated (R6) |
| Participant list filters by tournament and house | ✅ | 87 / 14 / 16 / 0 across the filter combinations |
| Create, view, edit, delete participants; changes appear in tournament/house data | ❌ | Create fails (R1, silently); edit link reloads the list (R5); delete untested (no way to recreate) |

### Admin area — Event setup and templates (9)

| Item | Status | Notes |
|---|---|---|
| List events and filter them by status | ⚠️ | List renders; **no filter control**, `?status=` ignored (R7) |
| Create, view details, edit, delete, update the status of an event | ❌ | Create fails (R1) → nothing to view/edit/status |
| Event details allow adding/removing participants, reject inappropriate/duplicate additions | 🔒 | No events |
| Result entry displays the event's participants and saves results/placements/points/records | ❌ | **R3** — `/Admin/Results/Create` → 500 |
| Result-entry actions lead to the expected event status and public update | 🔒 | Entry page 500s |
| Template list filters by class, gender, and category | ⚠️ | Controls + inline JS present; server ignores the query string; Total stays 154 (R7) — client-side behaviour unverifiable without a browser |
| Create, view, edit, delete, activate/deactivate, import event templates | ❌ | Create fails (R1), import fails (R1); edit works (*"Event template '100m' updated successfully."*); delete not exercised |
| Importing selected / all active templates creates the expected events without duplicates | ❌ | *"An error occurred while importing templates."* |
| Class groups can be listed and edited; changed max ages/descriptions reflected in classification | ⚠️ | List ✅, edit ✅ (*"Class group updated successfully."*, cache cleared); classification unverifiable — no participants; Class 1 data inconsistent (R14) |

### Admin area — Results and announcements (5)

| Item | Status | Notes |
|---|---|---|
| List, create, edit, delete results; totals, placements, points, record state retained | ❌ | Entry page 500s (R3); no result rows exist |
| Result changes update the relevant event, house, dashboard, and public result data | 🔒 | No results |
| List, create, edit, enable/disable, delete announcements | ✅ | Full lifecycle verified end-to-end, including public visibility |
| Announcement preview renders the authored Markdown safely; published view shows enabled only | ❌ | **R2** stored XSS; enabled-only filtering ✅ |
| Creating/changing/deleting an announcement updates the public dashboard without a manual refresh | ❌ | Stale until Refresh Cache (R4); SignalR push unverifiable without a browser |

### Admin area — Development-only tools (4)

| Item | Status | Notes |
|---|---|---|
| In Development only, the Developer page is available and reports its data counts | 🔒 | This deployment is non-Development (404) |
| Generate events, participants, participation, results produce the stated test data | 🔒 | No Developer page in this environment |
| Each cleanup action removes only its named test-data scope and refreshes counts | 🔒 | No Developer page in this environment |
| In non-Development environments, the Developer navigation/page is unavailable | ✅ | `/Developer`, `/Admin/Developer`, `/Admin/DevTools`, `/Admin/TestData` → 404; no nav link |
| **Note** | | The Developer checks can only be run against a Development deployment; if that is not available, mark them N/A |

### Public view — Dashboard and live updates (5)

| Item | Status | Notes |
|---|---|---|
| Dashboard loads current tournament summary: leaderboards, counts, announcements, update stream | ⚠️ | Renders all blocks; all counts 0 (B8); announcements render once created |
| Dashboard gracefully handles no active tournament or no data | ⚠️ | No-data ✅; no-active-tournament unreachable (R15) |
| Announcement/result/event-status changes reflected live | ❌ | Stale cache (R4) + no SignalR events generated without writes (R1) |
| Refresh endpoints return current content and recover from a temporary SignalR disconnect | ⚠️ | Endpoints 200 with correct partials when fresh, but stale until Refresh Cache (R4); reconnection not observable without a browser |
| Dashboard renders only the current `dashboard.js` wiring, no legacy inline handlers / `/Home/Get*` / `connection is not defined` | ❌ | **N6** — 4 `connection.` refs, 3 `/Home/Get` refs, 1 legacy `setInterval`, now traced to the announcements partial |

### Public view — Events, houses, results, and records (11)

| Item | Status | Notes |
|---|---|---|
| Events list shows active-tournament events with schedule/status and links to details | ⚠️ | Page + All/Upcoming/Completed buttons render; *"No events found"* (B8/R1) |
| Event details show event data/results and previous/next navigation works at both ends | 🔒 | No events |
| Houses list shows every house; details show active-tournament standings/results and link to participants and results | ✅ | 6 houses; details page complete; links resolve |
| Public house leader names use the attached user's approved display name; no IDs/usernames/emails | ✅ | Bell = **"House Leader"** (profile display name), Beckford = `admin` (its display name), others = "No house leaders assigned"; no GUID/e-mail anywhere |
| With no scored results, standings show no ranking rather than every house as first; scored ties shared-rank | ✅ | *"Overall Standing – No standings yet"*, division ranks `–`; scored-tie presentation n/a (no results) |
| House participant and results pages show the selected house only, use the active tournament, **agree with the dashboard athlete count**, and link back | ✅ | All three report 0 for Test 25; heading + colour + back links correct |
| Results list supports every supplied filter and reset, summary statistics, links to result details | ⚠️ | 4 stat tiles, 5 filters + reset, invalid values handled; `category`/`eventId` empty; no rows |
| Result detail links correctly to its house and event | 🔒 | No results |
| Records list supports filters/reset, existing/new/total counts, links to record details | ⚠️ | Same as Results; `category`/`year` empty; no rows |
| Announcement list displays enabled announcements in the expected priority/order; details open the selected item | ⚠️ | Enabled-only ✅, priority badge + timestamp ✅, *"View Details"* link present; the observed order is date-descending, so priority ordering could not be confirmed |
| Updates page displays recent updates and refreshes its feed | ⚠️ | Renders *"No updates yet"* with auto-refresh; no data |

### Public view — Public accessibility and account paths (6)

| Item | Status | Notes |
|---|---|---|
| All public navigation links work for an anonymous user (Dashboard, Houses, Events, Results, Records, Announcements, Updates, Privacy) | ✅ | All resolve (200, or 302→login for *House Leader Portal*) |
| A missing public item returns a safe not-found/error page without internal details | ✅ | 23/23 probes → branded 404, 8632 B |
| Sign-in, sign-out, access-denied and password-change paths redirect to the requested page | ⚠️ | Sign-in honours `ReturnUrl` (302 `/Admin`, `/HouseLeader`); sign-out is a POST form with antiforgery (present in the layouts, not exercised end-to-end); **no password-change page exists** (R16) |
| Administrator and House Leader navigation shown only to appropriate role/access | ✅ | HouseLeader-role user: no Admin link, `/Admin/*` → AccessDenied; admin: both; anonymous: `/Admin/*` → login |
| The branded `/Account/*` pages are the only public authentication surface; default `/Identity/Account/*` routes incl. self-registration unavailable | ✅ | All six Identity routes → 404 |
| Public, login and branded error responses include HSTS, nosniff, frame, referrer, permissions-policy **and Content-Security-Policy** | ❌ | Everything except **CSP** (B9) |

### Cross-area regression checks (8)

| Item | Status | Notes |
|---|---|---|
| Every state-changing form rejects a missing or invalid anti-forgery token | ✅ | 400 page on `POST /Admin/Houses/Create`, `/Admin/Tournaments/SetActive/{id}`, `/Admin/Users/Create`, `/Account/Login`, `/Account/Logout` without a token |
| Forms and links remain usable on mobile-sized screens | ⚠️ | Viewport meta, Bootstrap 5.3.8 grid, navbar togglers present; no browser to render |
| A result entered in Admin is visible in House Leader and public views consistently | 🔒 | No results possible (R3/R1) |
| An event registration made by a House Leader is visible to Admin result entry and public views | 🔒 | No events/participants (R1) |
| Authentication and authorization prevent anonymous or incorrectly privileged users from performing House Leader/Admin actions | ✅ | 14 anon GET routes → 302 login; 9 anon POSTs inert; HouseLeader-role user → AccessDenied on `/Admin/*` |
| Errors are user-friendly, no unhandled exception page, server log contains the error | ⚠️ | 400/404/405/500 pages are branded and leak nothing ✅; but the 500 (R3), the swallowed exceptions (R1) and the console `ReferenceError` (N6) all need log/reporting attention |
| A warm `/Result` request completes within target and produces no 5xx; cold-start recorded separately | ✅ | Warm: 319 ms (sweep), 281 / 354 / 485 ms earlier; no 5xx. Cold start: one 18.8 s `/Result` observed 2026-12-25 09:20 |
| An authenticated session remains valid through an application restart or deployment swap, and monitoring shows no unexplained 502 burst | 🔒 | No 502s in round 4 (~110 requests). Cannot force a restart; round-2 evidence (sessions invalidated after a recycle) suggests this will fail → check Data Protection key persistence |

**Round-4 totals: 23 ✅ · 19 ⚠️ · 18 ❌ · 24 🔒 (84 items).**

---

## 5. Suggested fix order

1. **R1** — restore the create paths (Houses, Participants, Events, Event Templates, import) and make the admin participant handler report failures. Nothing else in the scoring pipeline can be verified until this works. Check the int-PK `IDENTITY` columns first.
2. **N1** — fix the `/HouseLeader` ↔ `/HouseLeader/Dashboard/Select` loop, and re-test with a **HouseLeader-role** account (the `houseleader@local` credential is an admin and hides it).
3. **R2** — sanitise announcement Markdown (disable HTML passthrough, block `javascript:`/`data:` links).
4. **R3** — make `/Admin/Results/Create` tolerate a missing event instead of 500.
5. **R4** — evict the dashboard cache from every mutating write (tournaments, announcements, results, events, participants) — or drop the cache.
6. **R5 / R6 / R7 / R8 / R9** — participant edit route; admin house leader list + tournament-scoped counts + user picker; admin event status filter and real template filtering; admin house switching; user delete.
7. **B9 / N6** — restore the CSP; delete the legacy inline scripts from the announcements partial and dashboard view.
8. **R10** — make `AgeDate` nullable/validated and backfill both tournaments; seed the active tournament (B8) with participants, events (one unscored, one limited), results, a record and an announcement.
9. **R11–R16** — TempData consumption, Unregister/NotAllowed copy and links, class-group data, Deactivate button, password change.
10. **Environment** — if you can, run the Developer-page checks against a Development deployment; and give the next round a **non-admin** HouseLeader account (or confirm `houseleader@local` is meant to be an admin).

---

## 6. State changes made by this audit (and what to clean up)

| What | Result |
|---|---|
| Tournaments `QA Tournament 20261225`, `QA Active Test` | Created → edited → activated → deleted. **Removed.** Test 25 restored as the active tournament. |
| Test 25 `AgeDate` | Temporarily set to 2026-01-01 to test participant creation, then **restored to 0001-01-01** |
| Announcements (3, incl. the XSS test) | Created → one disabled → all **deleted** (`/Announcement` is back to *"No Active Announcements"*) |
| User `qa.leader.round4@example.com` (role HouseLeader) | Created, used for the N1 repro, registered/unregistered as Campbell leader, then **disabled**. **Still present in the DB — cannot be deleted (R9).** Please remove it when convenient. |
| House 6 (`Wortley`) | Edit submitted with identical values → *"House Wortley updated successfully."* (no change) |
| Event template `100m` (id `cdd03100…`), Class group 1 | Saved with their existing values (no functional change) |
| Houses / Participants / Events / Templates | **No rows created** — every create attempt failed (R1) |
| `RefreshCache` | Run several times; final state: Test 25 active, 0 participants/events/results/records/announcements in it, 87 participants still in *Sports Day Test 2024*, 6 houses, 7 users |

---

**Artefacts:** `C:\Users\silve\Documents\Goose\SportsDayManager\verify\`

- `lib.ps1`, `r4-helpers.ps1` — HTTP harness (`Invoke-Site`, cookie jars per session, `Get-MainText`, `Get-Inputs`, `Get-Forms`, `Get-AntiforgeryToken`, `Submit-Form` with alert/validation capture)
- `r4-00-login-inspect.ps1` … `r4-37-final.ps1` — round-4 probes (login surface, ACL matrix, create matrix, tournaments, activation/cache, houses/participants, announcements lifecycle + XSS, leader-role user + N1 loop trace, templates, cleanup)
- `out\r4-*.txt` — raw output; `out\r4-public-sweep.txt` — the round-3 public sweep re-run on this build; `out\r4-login.html`, `out\r4-admin-users.html`, `out\r4-admin-tournaments.html`, `out\r4-hl-add-participant.html`, `out\r4-public-announcement.html` — saved HTML evidence
- `out\checklist-v2.txt` — the updated 84-item checklist used for §4
- `cookies-admin.json`, `cookies-hl.json`, `cookies-hl2.json` — the admin / "houseleader" (admin) / HouseLeader-role sessions
