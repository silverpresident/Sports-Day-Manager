# Feature Verification Report — St Jago High School Sports Day (demo site)

- **Site tested:** https://stjago-sportsday-demo-hvgvgsgbe4e0bsfz.eastus2-01.azurewebsites.net/
- **Date / time:** 2026-12-24, 12:29–13:25 (America/New_York)
- **Tested by:** goose (HTTP-level testing: PowerShell/HttpClient with cookie sessions, HTML/script inspection; no GUI browser)
- **Environment:** Production-style Azure App Service (HTTPS only, HSTS, Application Insights enabled). Active tournament in DB: **"Test 25" (Wed 23 Dec 2026)**.
- **Accounts used:** anonymous only. **No Administrator or House Leader credentials were available**, so every authenticated section of the checklist is **BLOCKED / not verified** (see last section).
- **Database state:** the checklist precondition ("at least one active tournament, houses, participants, events and results") is **not met** — Test 25 has 6 houses but **0 events, 0 participants, 0 results, 0 records, 0 announcements**. All "empty state" behaviour could be verified; nothing that needs real data could.

**Status legend:** ✅ Works · ❌ Does not work (bug) · ⚠️ Partially works / needs data · 🔒 Blocked (needs login)

---

## 1. What works (verified)

### Public area (anonymous)

| # | Check | Result |
|---|-------|--------|
| 1 | Public navigation — Dashboard, Houses, Events, Results, Records, Announcements, Updates, Privacy all return 200 and render | ✅ |
| 2 | Dashboard loads tournament header (name + date + "0 / 0 Events Complete"), stat tiles (Events/Athletes/Results/Records), announcements, live-update stream, leaderboard, quick links | ✅ (empty states) |
| 3 | Dashboard handles **no data** gracefully — "No active announcements", "No updates yet", "No points recorded yet", "0 Athletes" | ✅ |
| 4 | Dashboard "no active tournament" message | 🔒 needs admin to deactivate/activate tournament |
| 5 | Houses list shows all 6 houses (Beckford, Bell, Campbell, Nutall, Smith, Wortley) with Details / Members / Results links | ✅ |
| 6 | House details shows colour, active tournament, points, division rankings, overall leaderboard, event-results empty state, links to members/results | ⚠️ works, but exposes raw user GUID (Bug B3) |
| 7 | House participant and results pages load for all 6 houses, show only that house, and link back to House Details | ✅ |
| 8 | Events page renders the schedule table (Event/Division/Class/Schedule/Status/Points/Actions) with "No events found" empty state; All/Upcoming/Completed filter buttons present | ✅ (filtering itself untestable with 0 events) |
| 9 | Results page renders title, 4 stat tiles, filter form (Division/Class/Category/House/Event) + reset link, and "No Results Found" empty state | ⚠️ House and Category dropdowns are empty (Bug B7) |
| 10 | Results/Records filters accept arbitrary/invalid query values (`division=99`, `page=999`) without 500 errors | ✅ |
| 11 | Records page renders 3 counters, full filter form (incl. New-only / Existing-only), reset link, and "No Records Found" empty state | ✅ |
| 12 | Announcements page renders the active-tournament header and the "No Active Announcements" empty state | ✅ |
| 13 | Updates page renders event-update stream, SignalR wiring, and auto-refresh (reload every 2 min) | ✅ |
| 14 | Announcement page auto-refreshes (reload every 2 min) | ✅ |
| 15 | Public partial endpoints `/Dashboard/GetAnnouncements`, `/Dashboard/GetLeaderboard`, `/Dashboard/GetUpdates` return 200 partial HTML to anonymous users | ✅ |
| 16 | SignalR hub `/SportsHub` reachable anonymously (negotiate → 200, WebSockets/SSE/Long-Polling offered); `withAutomaticReconnect()` configured | ✅ (hub reachable; see Bug B1/B2 for the client wiring) |
| 17 | Missing item ids return 404, not 500: `/House/Details/9999`, `/Event/Details/9999`, `/Result/Details/9999`, `/Announcement/Details/9999`, `/House/Participants/9999`, `/House/Results/9999` | ⚠️ 404 but **blank body** (Bug B4) |
| 18 | Malformed ids (`abc`, `0`, `-1`) return 404, no unhandled exception page | ✅ |
| 19 | Copyright footer + Privacy link (`/Dashboard/Privacy`) work; Privacy page is complete | ✅ |
| 20 | Mobile viewport meta tag present (`width=device-width, initial-scale=1.0`); Bootstrap 5.3.8 responsive layout + navbar toggler in markup | ⚠️ static check only (no browser screenshot test) |
| 21 | Layout/pages do not leak internal error details to anonymous users | ✅ |

### Security / account paths (anonymous)

| # | Check | Result |
|---|-------|--------|
| 22 | `/Admin`, `/HouseLeader`, `/Developer`, `/Tournament/*`, `/Event/Create`, `/Participant/Create`, `/Account/Manage`, `/Account/Register` all 302 → `/Account/Login?ReturnUrl=…` for anonymous | ✅ |
| 23 | Anonymous POST to protected routes (`/Tournament/Create`, `/Event/Create`, `/House/Create`, `/Announcement/Create`, `/HouseLeader/Register`, `/Developer/GenerateAll`, `/Admin/RefreshCache`, `/Announcement/Delete/1`, `/Tournament/Activate/1`) does **not** execute — redirected to Sign In | ✅ |
| 24 | Login form includes `__RequestVerificationToken`; POST **without** token rejected with HTTP 400 | ✅ (body is empty — see Bug B6) |
| 25 | Wrong credentials → stays on Sign In page with "Invalid login attempt." (no stack trace) | ✅ |
| 26 | `/Account/AccessDenied` renders a friendly page ("Access Denied …") with working Home and Sign In links | ✅ |
| 27 | `http://` → `https://` 301 redirect; `Strict-Transport-Security: max-age=2592000` present | ✅ |
| 28 | Sign-in / external login form posts to `/Account/ExternalLogin?returnUrl=…` with antiforgery token | ✅ (Google flow itself not exercised) |
| 29 | Account endpoints `/Account/Register`, `/Account/ForgotPassword`, `/Account/ConfirmEmail`, `/Account/ResetPassword`, `/Account/Logout` exist (redirect to login when anonymous) | ✅ |
| 30 | Administrator / House Leader navigation shown only to authenticated users (anonymous nav shows "Sign In" only) | ✅ (for anonymous side; role side 🔒) |

### Anonymous-only parts of the Admin / House Leader sections

| # | Check | Result |
|---|-------|--------|
| 31 | In non-Development environments the Developer navigation/page is unavailable — `/Developer` and `/Developer/Index` are authentication-protected (302 → Sign In) and no Developer link appears in the public nav | ✅ (as seen anonymously) |
| 32 | House Leader portal requires authentication — `/HouseLeader` → Sign In | ✅ |

---

## 2. What does not work (bugs found)

| ID | Title | Severity | Area |
|----|-------|----------|------|
| B1 | Public dashboard calls **auth-only** endpoints (`/Home/GetAnnouncements`, `/Home/GetLeaderboard`); anonymous visitors get the **Sign In page HTML injected** into the announcements card and into every `.list-group` | **High** | Public dashboard / live updates |
| B2 | Public dashboard builds **two SignalR connections** (`var connection` re-declared) and registers duplicate `ReceiveAnnouncement` / `ReceiveResult` handlers; one handler targets `$('.list-group')` (all list groups incl. Quick Links) | **High** | Public dashboard / SignalR |
| B3 | House Details displays the house leader as a **raw user GUID** (`1c41658a-4d4e-404a-a51a-9b3d72bd3612`) instead of a name/email | Medium | Public / House Leader |
| B4 | 404 responses return an **empty body** (0 bytes) — no friendly "not found" page | Medium | Error handling |
| B5 | Unknown/unmatched URLs redirect to Sign In instead of 404 (e.g. `/some-nonexistent-page`, `/robots.txt`, `/Error`, `/Home/Privacy`) | Medium | Routing / error handling |
| B6 | Antiforgery rejection returns `400` with an **empty body** (no user-friendly message) | Low | Forms |
| B7 | Results (and Records) filter dropdowns for **House** and **Category** (and **Event**, **Year**) have no options at all | Medium (verify with data) | Public filters |
| B8 | Active demo tournament is completely empty (0 events/athletes/results/records/announcements) — most live/real-data checklist items cannot be demonstrated on this deployment | Info / env | Demo data |
| B9 | Missing security headers: only HSTS is sent (no `X-Content-Type-Options`, `X-Frame-Options`, `Content-Security-Policy`, `Referrer-Policy`) | Low | Hardening |
| B10 | Login page states "By signing in, you agree to our Terms of Service and Privacy Policy" but neither is a link (Privacy is only in the footer) | Low | Login page |

---

## 3. Bug details (for fixing)

### B1 — Public dashboard polls authenticated endpoints and injects the Sign In page into the dashboard (High)

**Where:** `/` (public Dashboard page), inline scripts at the end of the page (two separate `<script>` blocks).

**Evidence:**

- `/` contains these calls (inline JS):
  - `setInterval(function() { $.get('/Home/GetAnnouncements', function(data) { $('#announcements').html(data); }); }, 120000);`
  - `connection.on("ReceiveAnnouncement", function () { $.get('/Home/GetAnnouncements', …$('#announcements').html(data) …); });`
  - `connection.on("ReceiveResult", function () { $.get('/Home/GetLeaderboard', function(data) { $('.list-group').html(data); });});`
- Actual responses when called anonymously (HTTP 200 — **not** a 401/302, because the auth redirect is followed and returns the Sign In HTML):
  - `GET /Home/GetAnnouncements` → `200`, 14 726 bytes, `<title>Sign In - St Jago High School Sports Day</title>`
  - `GET /Home/GetLeaderboard` → `200`, 14 722 bytes, `<title>Sign In - St Jago High School Sports Day</title>`
  - By contrast the correct public endpoints return small partials: `GET /Dashboard/GetAnnouncements` → `200`, 720 bytes (announcements partial); `GET /Dashboard/GetLeaderboard` → `200`, 492 bytes; `GET /Dashboard/GetUpdates` → `200`, 3 054 bytes.

**Impact (reproduce in an anonymous browser):**
1. Open `/` and wait 2 minutes (or trigger a `ReceiveResult` broadcast from the hub).
2. The **Announcements** card (`#announcements`) is replaced by the entire full-page Sign In form (nested `<html>` inside a card body).
3. On a `ReceiveResult` event, `$('.list-group').html(data)` replaces the content of **every** `.list-group` on the page — the leaderboard **and the Quick Links card** get the login page (or, if the request was authorised, the leaderboard partial gets duplicated/nested).

**Expected:** public page only calls the anonymous partial endpoints (`/Dashboard/GetAnnouncements`, `/Dashboard/GetLeaderboard`, `/Dashboard/GetUpdates`) and only updates its own containers.

**Likely cause:** the dashboard view was built from two copies of the live-update script — one written against the Admin `Home` controller (`/Home/GetAnnouncements`, `/Home/GetLeaderboard`, which are `[Authorize]`), one written against the public `Dashboard` controller. Both ended up on the page. Also `Home/GetAnnouncements` and `Home/GetLeaderboard` returning the login page for AJAX (`X-Requested-With`) callers hides the failure — consider returning `401/403` for AJAX/partial requests (or `Challenge` without redirect for `X-Requested-With`).

**Fix:**
1. In the public dashboard view remove the `/Home/*` script block (or change it to `/Dashboard/*`) so only one set of handlers exists (see B2).
2. Scope the leaderboard refresh to `#leaderboard-container` (`$('#leaderboard-container').html(data)`), never `$('.list-group')`.
3. Optionally make the `Home` partial actions return `Unauthorized()`/`Forbid()` for AJAX requests instead of a 302 to Login, so this class of bug is visible rather than silently injecting a login form.

---

### B2 — Two SignalR connections and duplicate event handlers on the public dashboard (High)

**Evidence (from `GET /`):**
- `HubConnectionBuilder` appears **twice** in the page, each inside `var connection = new signalR.HubConnectionBuilder().withUrl("/SportsHub").withAutomaticReconnect().build();` followed by `connection.start()`.
- `setInterval` appears **twice** (2-minute announcement refresh using `/Home/GetAnnouncements`, and a second 2-minute timer that refreshes announcements + updates + leaderboard using `/Dashboard/*`).
- Handlers registered twice with different behaviour:
  - `connection.on("ReceiveAnnouncement", …)` → `/Home/GetAnnouncements` (first connection)
  - `connection.on("ReceiveAnnouncement", …)` → `refreshAnnouncements()` (`/Dashboard/GetAnnouncements`) (second connection)
  - `connection.on("ReceiveResult", …)` → DOM append to `#updateList` (first connection)
  - `connection.on("ReceiveResult", …)` → `/Home/GetLeaderboard` + `$('.list-group').html(data)` (first connection)
  - `connection.on("ReceiveResult", …)` → `refreshLeaderboard(); refreshUpdates();` (second connection)
- `var` redeclaration means both connection objects keep running (the first one is not closed), so the browser opens **two concurrent SignalR connections** to `/SportsHub` and both sets of handlers fire.

**Impact:** duplicate DOM inserts, doubled network traffic, race conditions, two reconnect loops, and the B1 corruption. Because a client with `withAutomaticReconnect` only reconnects its own connection, a reconnect test shows two independent reconnection cycles.

**Fix:** define the connection **once** (ideally in `site.js` or a shared partial), register each handler once, and let a single `refresh*` function own each container.

---

### B3 — House leader shown as a raw GUID on the public House Details page (Medium)

**Repro:** `GET /House/Details/1` → "House Leaders" card:

```html
<li class="list-group-item d-flex align-items-center px-0">
    <i class="bi bi-person-circle me-2 text-success"></i>
    <span>1c41658a-4d4e-404a-a51a-9b3d72bd3612</span>
</li>
```

Houses 2–6 currently show no leader entry (card renders empty list).

**Expected:** the leader's display name (and/or email), e.g. "Jane Smith", like the rest of the UI.
**Likely cause:** the view binds the house-leader entity's `UserId` (or `HouseLeaderId`) instead of the related `ApplicationUser`'s name; the navigation property is probably not `Include`d in the query in `HouseController.Details` (or the view uses `leader.UserId` directly). It also leaks an internal identifier publicly.
**Fix:** `Include(h => h.HouseLeaders).ThenInclude(hl => hl.User)` in the controller query and render `leader.User.FullName ?? leader.User.Email`; fall back to "No leader assigned" when the collection is empty.

---

### B4 — 404 responses are completely blank (Medium)

**Repro:** `GET /House/Details/9999` (and `/Event/Details/9999`, `/Result/Details/9999`, `/Announcement/Details/9999`, `/House/Participants/9999`, `/House/Results/9999`, `/House/Details/abc`, `/House/Details/0`) → `HTTP 404`, `Content-Length: 0`, no HTML at all.

**Expected (checklist item):** "A missing public item returns a safe not-found/error page without internal details."
**Cause:** the app returns `NotFound()` with no view, and no `UseStatusCodePagesWithReExecute("/Error")`/custom 404 page is configured for production.
**Fix:** add a friendly 404 page (`Views/Shared/NotFound.cshtml` or `Error.cshtml`) and wire `app.UseStatusCodePagesWithReExecute("/Error/{0}")`; make detail actions `return NotFound()` after the re-execute middleware is in place. Ensure the error page contains no exception details.

---

### B5 — Unknown URLs redirect to Sign In instead of 404 (Medium)

**Repro (anonymous):**
- `GET /some-nonexistent-page` → `302` → `/Account/Login?ReturnUrl=/some-nonexistent-page`
- `GET /robots.txt` → `302` → `/Account/Login?ReturnUrl=/robots.txt`
- `GET /Error` → `302` → `/Account/Login?ReturnUrl=/Error`
- `GET /Home/Privacy` → `302` → `/Account/Login?ReturnUrl=/Home/Privacy`

**Expected:** unknown public URLs should return the 404 page; only protected routes should redirect to Sign In. This behaviour makes it impossible to show a not-found page to anonymous visitors and turns every bot probe/typo into a redirect to the login page.
**Likely cause:** a global fallback authorization policy / `FallbackPolicy = RequireAuthenticatedUser` (or a catch-all route with `[Authorize]`) is applied to all unmatched requests.
**Fix:** keep the fallback policy for controllers that need it, but explicitly allow anonymous access to a catch-all 404 route and to `/robots.txt`, or configure the fallback policy only for the area routes.

---

### B6 — Antiforgery failure returns 400 with an empty body (Low)

**Repro:** `POST /Account/Login?returnUrl=/` with `Email`, `Password`, **no** `__RequestVerificationToken` → `HTTP 400`, 0-byte body.
**Expected:** rejection (it does reject — good) plus a friendly page/message instead of a blank response.
**Fix:** configure `AntiforgeryOptions` / a status-code page for 400, or catch the `AntiforgeryValidationException` and re-render the form with an error message.

---

### B7 — Public Results/Records filter dropdowns are empty (Medium, confirm once data exists)

**Repro:** `GET /Result` (anonymous). The filter form has:
- `Division`: Boys / Girls / Open ✅
- `Class`: Open / Class 1–4 ✅
- `Category`: only "All Categories" — **no options**
- `House`: only "All Houses" — **no options**, despite 6 houses existing and being listed on `/House`
- `Event`: only "All Events" — **no options** (expected: no events in Test 25, but the list is empty)

`GET /Record` also has empty `Category` and `Year` lists (no records exist yet, so this is expected until data exists).

**Expected:** the House filter should list all active houses regardless of whether results exist; Category should be populated from event categories/templates.
**Likely cause:** the filter options are built from the existing *results* (e.g. `results.Select(r => r.House).Distinct()`) instead of from the `Houses` / `Categories` tables.
**Verify/fix:** reproduce after creating at least one result; if the lists are still derived from results, change the queries to load `_context.Houses.Where(h => h.Active)` and the categories lookup for the filter dropdowns.

---

### B8 — Demo database is empty (environment)

Test 25 has 6 houses, **0 events, 0 participants, 0 results, 0 records, 0 announcements**; only 1 house has a leader (a GUID, see B3). Consequently the following checklist areas cannot be exercised on this deployment at all: event details, result entry, points/leaderboards, records, announcements, live updates, event registrations, and all Admin/House Leader pages. The **Developer** page (test-data generator) is auth-protected, so generating data requires an Admin login.
**Action:** either seed demo data or provide admin credentials so the Developer tools can generate it.

---

### B9 — Security headers (Low)

Observed response headers on `/`: `Strict-Transport-Security`, `Server: Kestrel`, `Content-Type`, `Transfer-Encoding`, `Request-Context` (App Insights). Missing: `X-Content-Type-Options: nosniff`, `X-Frame-Options` / `frame-ancestors`, `Content-Security-Policy`, `Referrer-Policy`. Not a checklist failure, but worth adding.

---

### B10 — Login page legal text is not linked (Low)

"By signing in, you agree to our Terms of Service and Privacy Policy" — plain text; neither is a hyperlink (Privacy is reachable only via the footer `/Dashboard/Privacy`, and there is no Terms page in the app at all).

---

## 4. Blocked / not verified (needs credentials)

**Blocker:** the site has no self-registration (`/Account/Register` requires authentication; Sign In offers Google SSO or email/password only), and no Administrator or House Leader credentials were supplied. Every check below is therefore **not verified** — it is neither a pass nor a fail.

**Admin area (all 28 items in the checklist):** dashboard counts + refresh cache; tournament list/create/view/edit/delete; activate tournament and its effect on public/leader views; publish points standings (+ no-placed-results path); tournament `AgeDate` create/edit (**known defect expected to fail — the checklist warns the create/edit POST binding omits `AgeDate`**); houses CRUD + house details/event views; add/remove house leader; participant list filtering + CRUD; events list/filter/CRUD/status change; event details add/remove participants; result entry/save/finalize; template list filters + CRUD/activate/deactivate/import (selected + all active); class group list/edit; results CRUD + propagation; announcements CRUD/preview/enable + public view; Developer page (Development only) + generate/cleanup tools.

**House Leader area (all 20 items in the checklist):** registration as leader; duplicate-registration prevention; house selection (leader = own house, admin = any); not-allowed/registration path for non-leaders; dashboard contents; no-active-tournament message; unregister + access denial until re-selected; participant list scope/ordering; add participant + age calculation from tournament age date; edit participant + recalculated age; delete confirmation + delete; validation feedback; cross-house access denial; event list/details; eligible vs already-registered separation; registration + duplicate prevention; cross-house registration prevention; per-house limit; unregister (own only); division/class-group eligibility incl. open division/class edge cases and class-group age assignment (**known verification risk** flagged in the checklist).

**Public items still needing data/admin actions:** announcement/result/event-status live propagation; SignalR disconnect/reconnect recovery; event list with real events + schedule/status/links; event details + prev/next navigation at both ends; house details with standings/results; results list with every filter + reset + stats + links; result detail house/event links; records list filters + counts + event-record link; announcement list ordering + detail; updates feed with real entries; sign-in redirect back to requested page; password-change path; role-specific navigation; cross-area regressions (result visible in leader/public views; leader registration visible in admin/public; anonymous/incorrect-role denial on every state-changing action; anti-forgery on every form; mobile form usability in a real browser).

---

## 5. How to finish the verification

1. Provide one **Administrator** account and one **House Leader** account (or enable a temp demo login) → my test harness (`verify/lib.ps1`) can then drive every Admin/House Leader form and verify persistence, validation, authorization and CSRF end-to-end.
2. Confirm whether the target environment is Development or Production (determines whether the Developer page is expected to be reachable for an admin).
3. Either seed the demo DB (events, participants, results, records, announcements) or authorise using the Developer page to generate it.

**Test artefacts:** raw pages, endpoint probes and scripts are in `C:\Users\silve\Documents\Goose\SportsDayManager\verify\` (`probe*.ps1`, `out\*.html`).

---

## 6. Item-by-item checklist walkthrough

Status key: ✅ works · ❌ fails (bug id) · ⚠️ partial / needs data · 🔒 blocked: needs Admin or House Leader login

### House Leader area — Access and dashboard (7/7 🔒)
| Check | Status |
|---|---|
| Signed-in eligible user can register as a house leader | 🔒 (anonymous POST to `/HouseLeader/Register` is redirected to Sign In — good) |
| A user already registered as a leader is not registered twice | 🔒 |
| A user can select the house they are permitted to manage; admin can select any house | 🔒 |
| A user without a house-leader assignment sees the not-allowed/registration path | 🔒 |
| Dashboard shows selected house, active tournament, participants, totals, points, events with registrations | 🔒 |
| Dashboard handles absence of an active tournament with a clear message | 🔒 |
| Leader can unregister; portal denies access until a valid house is selected again | 🔒 |

### House Leader area — Participant management (7/7 🔒)
| Check | Status |
|---|---|
| Participant list contains only selected house's participants in active tournament, correctly ordered | 🔒 |
| Leader can add a participant with required details, assigned to selected house + active tournament | 🔒 |
| Age calculated from tournament age date when participant added | 🔒 (checklist flags this as a known verification risk) |
| Leader can edit participant; recalculated age + updated values shown | 🔒 |
| Leader can open delete confirmation and delete participant | 🔒 |
| Invalid/missing form values remain on form with validation feedback, no create/alter | 🔒 (anonymous POST is rejected by auth before validation) |
| Requests for another house's participant cannot view, edit, delete | 🔒 |

### House Leader area — Event registrations (8/8 🔒)
| Check | Status |
|---|---|
| Event list shows active-tournament events, per-event house/registration counts, house's registered participants | 🔒 (no events exist in Test 25 either) |
| Event details show selected event + selected house's registrations | 🔒 |
| Registration screen separates eligible available participants from already-registered | 🔒 |
| Leader can register an eligible participant; counts/list update | 🔒 |
| Prevents duplicate registration for same participant + event | 🔒 |
| Prevents registration of a participant from another house | 🔒 |
| Per-house participant limit enforced when set | 🔒 |
| Unregister own house registration; other house's registration cannot be removed | 🔒 |
| Eligibility respects division and class group (incl. open division/open class edge cases) | 🔒 (known verification risk) |

### Admin area — Dashboard and tournaments (7/7 🔒)
| Check | Status |
|---|---|
| Dashboard shows counts (tournaments, events, participants, results, announcements, houses) + active tournament + recent activity | 🔒 |
| Refresh cache updates dashboard data without error | 🔒 (anonymous `/Admin/RefreshCache` POST → Sign In) |
| Admin can list/create/view/edit/delete tournaments | 🔒 |
| Activating tournament makes it active for House Leader + public areas; switching updates those views | 🔒 |
| Publishing points standings creates announcement, refreshes summaries, visible publicly | 🔒 |
| Publishing with no placed results shows expected no-results message, no misleading announcement | 🔒 |
| Tournament age date survives create + edit, then supports age calculations | 🔒 (**expected defect per checklist** — POST binding omits `AgeDate`) |

### Admin area — Houses, leaders, participants (5/5 🔒)
| Check | Status |
|---|---|
| Admin can list/create/view/edit/delete houses | 🔒 |
| House details and house-event views show expected related data | 🔒 |
| Admin can add a user as house leader and remove a house-leader assignment | 🔒 |
| Participant list filters by tournament and house | 🔒 |
| Admin can create/view/edit/delete participants; changes appear in tournament/house data | 🔒 |

### Admin area — Event setup and templates (7/7 🔒)
| Check | Status |
|---|---|
| Admin can list events and filter by status | 🔒 |
| Admin can create/view/edit/delete an event and update its status | 🔒 |
| Event details allow adding/removing participants, reject inappropriate/duplicate additions | 🔒 |
| Result entry displays participants, saves values/placements/points/record indicators | 🔒 |
| Result-entry actions lead to expected event status and public update | 🔒 |
| Template list filters by class, gender, category | 🔒 |
| Admin can create/view/edit/delete/activate/deactivate/import event templates | 🔒 |
| Importing selected templates and all active templates creates expected events in active tournament without duplicates | 🔒 |
| Class groups can be listed/edited; changed max ages/descriptions reflected in classification/eligibility | 🔒 |

### Admin area — Results and announcements (5/5 🔒)
| Check | Status |
|---|---|
| Admin can list/create/edit/delete results; totals/placements/points/record state retained | 🔒 |
| Result changes update event, house, dashboard and public result data | 🔒 |
| Admin can list/create/edit/enable-disable/delete announcements | 🔒 |
| Announcement preview renders Markdown safely; published view shows enabled announcements only | 🔒 |
| Creating/changing/deleting an announcement updates public dashboard/view without a full refresh (SignalR) | 🔒 (and see B1/B2 — public SignalR wiring is broken for anonymous) |

### Admin area — Development-only tools (1/4 verified, 3/4 🔒)
| Check | Status |
|---|---|
| In Development only, Developer page is available and reports data counts | 🔒 (page is auth-protected; anonymous `/Developer` → Sign In) |
| Generate events, participants, participation, results produce stated test data | 🔒 |
| Each cleanup action removes only its named scope and refreshes counts | 🔒 |
| In non-Development environments the Developer nav/page is unavailable | ✅ for anonymous: no Developer link in public nav; `/Developer` and `/Developer/Index` require authentication |

### Public view — Dashboard and live updates (4 items)
| Check | Status |
|---|---|
| Dashboard loads current tournament summary: overall/division leaderboards, counts, announcements, update stream | ✅ (header, counts, empty-state containers all render; no data yet) |
| Dashboard gracefully handles no active tournament or no data | ⚠️ no-data ✅; no-active-tournament 🔒 |
| Announcement, result/score, event-status changes in Admin are reflected by live/dashboard components | ❌ **B1 + B2** (public page calls auth-only `/Home/GetAnnouncements` & `/Home/GetLeaderboard`; anonymous gets Sign In page HTML injected; duplicate SignalR connections/handlers; `$('.list-group').html()` clobbers Quick Links) |
| Announcements and update-stream refresh endpoints return current content and recover from a temporary SignalR disconnect/reconnect | ❌ **B1** for announcements/leaderboard on the public dashboard (`/Dashboard/Get*` work; the page's own `/Home/Get*` calls do not); Updates/Announcements pages use 2-min `location.reload()`; `withAutomaticReconnect` is configured ✅ (reconnect not exercised) |

### Public view — Events, houses, results, records (8 items)
| Check | Status |
|---|---|
| Events list shows active-tournament events with schedule/status and links to details | ⚠️ page + table render, "No events found" (0 events); filter buttons are client-side JS, untestable with no rows |
| Event details show event data/results and previous/next navigation at both ends | 🔒 (no events exist) |
| Houses list shows every house; house details show active-tournament standings/results + links to participants and results | ✅ all 6 houses, details/participants/results all render and link back — **but B3: leader shown as raw GUID** |
| House participant and results pages show selected house only and link back to correct house/event details | ✅ (empty data, but page scoping + links correct) |
| Results list supports every supplied filter and reset, reports summary statistics, links to result details | ⚠️ page/stat tiles/filter form/reset all present; **B7** House + Category dropdowns have no options; no result rows to test links |
| Result detail links correctly to its house and event | 🔒 (no results) |
| Records list supports filters + reset, reports existing/new/total counts, links to event record details | ⚠️ page, 3 counters, full filter form + reset render; Category/Year lists empty (no records); data rows 🔒 |
| Announcement list displays enabled announcements in expected priority/order; announcement details open selected item | ⚠️ empty state "No Active Announcements" renders; details route exists (404 for missing id); data 🔒 |
| Updates page displays recent updates and refreshes its feed | ⚠️ page renders, SignalR wired, 2-min reload; no updates (empty data) |

### Public accessibility and account paths (4 items)
| Check | Status |
|---|---|
| All public navigation links work for an anonymous user: Dashboard, Houses, Events, Results, Records, Announcements, Updates, Privacy | ✅ (all HTTP 200, correct titles) |
| A missing public item returns a safe not-found/error page without internal details | ❌ **B4** (404 body is 0 bytes — no page) and **B5** (unknown URLs 302 → Sign In instead of 404) |
| Sign-in, sign-out, access-denied, password-change paths redirect to the requested public page after completion | ⚠️ login form preserves `ReturnUrl` in its action (`/Account/Login?ReturnUrl=…`) and AccessDenied page renders ✅; actual post-login redirect + sign-out + password-change 🔒 |
| Administrator and House Leader navigation is shown only to users with appropriate authenticated role/access | ✅ for anonymous (only "Sign In" + public links); role-based visibility 🔒 |

### Cross-area regression checks (6 items)
| Check | Status |
|---|---|
| Every state-changing form rejects a missing or invalid anti-forgery token | ⚠️ login POST without token → 400 ✅ (empty body, **B6**); `/Account/Login` + `/Account/ExternalLogin` forms carry tokens ✅; all other forms 🔒 |
| Forms and links remain usable on mobile-sized screens | ⚠️ markup-level only: viewport meta, Bootstrap responsive grid, navbar toggler present; no browser render check performed |
| A result entered in Admin is visible in House Leader and public views with consistent placement/points/record status | 🔒 |
| An event registration made by a House Leader is visible to Admin result entry and public event/house info | 🔒 |
| Authentication/authorization prevent anonymous or incorrectly privileged users from House Leader/Admin actions | ✅ anonymous side (all protected routes 302 → Sign In, POSTs not executed); incorrect-role side 🔒 |
| Errors are user-friendly, no unhandled exception page, server log contains relevant error entry | ⚠️ no exception pages seen (bad ids → 404, no 500); 404/400 UX is not user-friendly (**B4**, **B6**); server log not accessible from outside |

## 7. Per-section scorecard

| Checklist section | Items | ✅ Works | ⚠️ Partial | ❌ Fails | 🔒 Blocked |
|---|---:|---:|---:|---:|---:|
| House Leader — Access & dashboard | 7 | 0 | 0 | 0 | 7 |
| House Leader — Participant management | 7 | 0 | 0 | 0 | 7 |
| House Leader — Event registrations | 8 | 0 | 0 | 0 | 8 |
| Admin — Dashboard & tournaments | 7 | 0 | 0 | 0 | 7 |
| Admin — Houses, leaders, participants | 5 | 0 | 0 | 0 | 5 |
| Admin — Event setup & templates | 8 | 0 | 0 | 0 | 8 |
| Admin — Results & announcements | 5 | 0 | 0 | 0 | 5 |
| Admin — Development-only tools | 4 | 1 | 0 | 0 | 3 |
| Public — Dashboard & live updates | 4 | 1 | 1 | 2 | 1 |
| Public — Events, houses, results, records | 9 | 1 | 5 | 0 | 3 |
| Public — Accessibility & account paths | 4 | 1 | 2 | 1 | 0 |
| Cross-area regression | 6 | 1 | 2 | 0 | 3 |
| **Total** | **74** | **5** | **10** | **3** | **57** |
