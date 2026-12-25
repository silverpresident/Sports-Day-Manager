# Feature Verification Report — St Jago High School Sports Day (demo site)

**Round 3 (anonymous / public-only audit)**

- **Site:** https://stjago-sportsday-demo-hvgvgsgbe4e0bsfz.eastus2-01.azurewebsites.net/
- **Round 1:** 2026-12-24 12:29–13:25 (America/New_York)
- **Round 2:** 2026-12-24 14:39–15:50 (America/New_York)
- **Round 3 (this report):** 2026-12-25 09:20–09:45 (America/New_York) — latest deployed build, re-tested from scratch
- **Method:** HTTP-level testing (PowerShell + `System.Net.Http.HttpClient` with cookie jars), HTML/JS inspection, route probing. No GUI browser available on the test machine; no Python/Node.
- **Scope of this round (per request):** **ONLY what is publicly available to an anonymous visitor.** All Administrator and House-Leader checks are deliberately **out of scope** and will be run once credentials are supplied. See §5.
- **Database state (as observed anonymously):** active tournament **"Test 25" (Wednesday, 23 December 2026)** → 6 houses, **87 participants (16 / 14 / 15 / 14 / 14 / 14)**, **0 events, 0 results, 0 records, 0 announcements**.
- **Site availability during round 3:** healthy. ~60 anonymous requests, no 502s, no timeouts; all responses 200/302/404/405 in ≤ 1.1 s (one outlier, see N9).

Legend: ✅ works · ⚠️ partial / data-dependent · ❌ broken · 🔒 needs an authenticated account (deferred)

---

## 0. Round-3 headline

| | Round 1 | Round 2 | **Round 3 (public only)** |
|---|---|---|---|
| Bugs open | 10 (B1–B10) | 6 + 4 new (N1–N6) | **6 open + 3 new (N7–N9); 1 regression** |
| Public-verifiable checks | — | 12 ✅ / 11 ⚠️ / 8 ❌ | **6 ✅ / 12 ⚠️ / 1 ❌ / 5 🔒** |
| Worst finding | dashboard injects Sign-In page | House Leader redirect loop + 502s (N1/N2) | **House data contradicts itself: 87 participants exist, every count reports 0 (N7)** |

### What changed between round 2 and round 3

| Change | Round 2 | **Round 3** |
|---|---|---|
| Participant data | 0 participants | **87 participants seeded** across the 6 houses, 14–16 per house, with names/gender/class; house participant pages render them correctly |
| House leader display | `si------@gmail.com` (an email) | **`admin`** (Beckford, house 1) and **`qa.goose.20261224144241`** (Bell, house 2); houses 3–6 → "No house leaders assigned" (graceful). The email is gone, but a raw user-name identifier is now published — see N5 |
| `Content-Security-Policy` header | present (round 2) | **ABSENT on every response** — see N7/B9 note below; this is a **regression** |
| Other security headers | present | still present: `Strict-Transport-Security: max-age=2592000`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: camera=(), geolocation=(), microphone=()` |
| Site stability | repeated 502s | **no 502s in round 3** (~60 requests) |
| Events / results / records / announcements | 0 | still 0 (B8 partially improved) |
| 404 / 400 pages, route map, auth UI, legacy inline scripts | as reported | **unchanged** (N3, N4, N6 still reproduce exactly) |

---

## 1. What works (verified anonymously in round 3)

> Rows marked ❌ below are included for completeness because they sit in a "what works" table; they are regressions and are detailed in §3.

### Page availability and rendering

| # | Check | Result | Evidence (2026-12-25 09:39 run) |
|---|-------|--------|----------|
| 1 | All 8 public pages return 200 with correct titles and no server errors | ✅ | `/` 19592 B (1065 ms) "Home - …"; `/House` 17298 B (329 ms); `/Event` 16149 B (306 ms); `/Result` 16647 B (356 ms); `/Record` 16880 B (490 ms); `/Announcement` 10309 B (295 ms); `/Update` 16242 B (238 ms); `/Dashboard/Privacy` 11832 B (219 ms) |
| 2 | Public nav renders and every link resolves | ✅ | Nav: Dashboard→`/`, Houses→`/House`, Events→`/Event`, Results→`/Result`, Records→`/Record`, Announcements→`/Announcement`, Updates→`/Update`, Privacy→`/Dashboard/Privacy`; plus "View All"→`/Announcement`, "House Leader Portal"→`/HouseLeader`, "Sign In"→`/Account/Login` |
| 3 | Dashboard renders the tournament header, 4 stat tiles, announcements, updates, leaderboard and quick links | ⚠️ | Header: *"Test 25 · Wednesday, December 23, 2026 · 0 / 0 Events Complete"*; tiles *"0 Events / 0 Athletes / 0 Results / 0 Records"*; *"Leaderboard — No points recorded yet"*; Quick Links present. **All counts are 0 even though 87 participants exist (N7)** |
| 4 | Empty states are friendly and explicit | ✅ | "No active announcements", "No updates yet", "No points recorded yet", "No events found", "No Results Found / No results have been recorded yet for the active tournament", "No Active Announcements — There are currently no announcements to display", "No event results recorded yet" |
| 5 | Houses list shows every house | ✅ | 6 houses: Beckford, Bell, Campbell, Nutall, Smith, Wortley — each with *View Details / Members / Results* |
| 6 | House details shows standing, division rankings, leaders, overall leaderboard, event results | ✅ | `/House/Details/1`: *"Overall Standing 1st out of 6 houses · 0 Total Points · Division Rankings (Boys/Girls/Open) · House Leaders admin · Overall Leaderboard (6 houses, all 0) · Event Results — 0 events"*. Houses 3–6 show *"No house leaders assigned"* (no crash, no blank) |
| 7 | Houses list card does not leak data and pages are house-scoped | ✅ | `/House/Participants/{1..6}` all 200, house heading + house colour (Red/Green/Orange/Purple/Blue/Yellow) + *"Showing all participants for <House> house"*; rows 16/14/15/14/14/14 = **87**; table columns Name / Gender / Class / Notes; no pager, no cross-house leakage observed; "Back to Houses" + "House Details" links present |
| 8 | House results page is house-scoped | ❌ | Page renders, but reports **"0 Total Members … No members registered for this house"** for all 6 houses despite the participant lists above — see **N7** |

### Filters, query strings, and error handling

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 9 | Results page filter form is complete and reset works | ⚠️ | `division` = All Divisions / Boys / Girls / Open; `eventClass` = All Classes / Open / Class 1–4; `houseId` = All Houses / Beckford…Wortley (6); **`category` = All Categories only (0 real options)**, **`eventId` = All Events only (0 real options)** — data-driven, see B8 |
| 10 | Records page filter form (incl. New-only / Existing-only) | ⚠️ | `division` 4 options, `eventClass` 6 options, `showNewOnly` + `showExistingOnly` checkboxes present; **`category` and `year` empty** |
| 11 | Invalid / hostile query strings are handled gracefully (no 500, no reflection) | ✅ | `/Event?status=upcoming|completed|all` → 200; `/Result?division=Boys&eventClass=Class1&houseId=1` → 200; `/Result?division=99&houseId=99` → 200; `/Result?eventId=abc` → 200; `/Record?division=Girls&year=2025&showNewOnly=true` → 200; `/Record?showNewOnly=true&showExistingOnly=true` → 200; `/House/Details/1?x=%3Cscript%3Ealert(1)%3C/script%3E` → 200, payload not reflected |
| 12 | Missing public item → safe branded 404 with no internal detail | ✅ | **23/23 probes → 404, 8632-byte "Page Not Found" page** (*"The page you requested does not exist or may have moved. Return to Dashboard"*): `/nope-xyz`, `/robots.txt`, `/sitemap.xml`, `/Error`, `/Home/Privacy`, `/House/Details/9999`, `/House/Details/abc`, `/House/Details/0`, `/Event/Details/9999`, `/Event/Details/-1`, `/Result/Details/9999`, `/Announcement/Details/9999`, `/House/Participants/9999`, `/House/Results/9999`, `/health`, `/healthz`, `/HealthCheck`, `/api/health` |
| 13 | Wrong HTTP verb / missing antiforgery token → friendly 400/405 page | ✅ | `GET /Account/Logout` → **405**, `POST /Account/Logout` (anonymous, no token) → **400**; body *"We couldn't process your request — Please check your request and try again. If the problem continues, contact an administrator. Return to Dashboard"* (8707 B). `POST /Account/Login` without token → same 400 page |
| 14 | Bad credentials produce an inline message, not a crash | ✅ | `POST /Account/Login` bad creds → 200 "Sign In" page with "Invalid login attempt"; `POST /Identity/Account/Login` bad creds → 200 "Log in" page with the same message |
| 15 | http → https and transport security | ✅ | `http://…` → **301** to `https://…`; `Strict-Transport-Security: max-age=2592000`; `Server: Kestrel` |
| 16 | CSP header | ❌ | **Not sent** on any page (see B9-regressed) |
| 17 | Login page privacy link | ✅ | "By signing in, you acknowledge our Privacy Policy." → real link, `/Dashboard/Privacy` 200 |
| 18 | Antiforgery tokens on public forms | ✅ | Token present on the Sign In form; missing token → 400 page (item 13) |

### Live components (public)

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 19 | Public refresh partials return content anonymously | ✅ | `/Dashboard/GetAnnouncements` 200 / 720 B; `/Dashboard/GetUpdates` 200 / 3054 B; `/Dashboard/GetLeaderboard` 200 / 492 B. Legacy `/Home/GetAnnouncements` and `/Home/GetLeaderboard` are correctly **404** now |
| 20 | SignalR hub reachable anonymously | ✅ | `POST /SportsHub/negotiate` → 200, 316 B |
| 21 | Dashboard JS wiring | ⚠️ | `/js/dashboard.js` (1181 B) is correct: one `HubConnectionBuilder().withUrl("/SportsHub").withAutomaticReconnect()`, handlers `ReceiveAnnouncement`/`ReceiveUpdate`/`ReceiveResult` → the three `/Dashboard/Get*` partials, one 120 s `setInterval`. **But the view still renders three legacy inline script blocks that throw `ReferenceError: connection is not defined` and poll `/Home/GetAnnouncements` (404) every 2 minutes — N6** |
| 22 | Event / Result / House pages have their own progressive-enhancement scripts | ✅ | `/Event`: 4 `data-filter` buttons + filter JS (`All / Upcoming / Completed` + Division/Class); `/Result`: row `aria-label` script; `/House`: card `aria-label` script |
| 23 | Mobile markup | ⚠️ markup-level only | `<meta name="viewport" content="width=device-width, initial-scale=1.0" />`; Bootstrap 5.3.8; responsive grid and navbar toggler present. No real device/viewport rendering was possible (no browser on the test host) |

### Access control and account paths (anonymous-observable only)

| # | Check | Result | Evidence |
|---|-------|--------|----------|
| 24 | Every protected GET redirects anonymous users to Sign In with a ReturnUrl | ✅ | **15/15 → 302 `/Account/Login?ReturnUrl=<path>`**: `/Admin`, `/Admin/Dashboard`, `/Admin/Tournaments`, `/Admin/Events`, `/Admin/Houses`, `/Admin/Participants`, `/Admin/Results`, `/Admin/Announcements`, `/Admin/EventTemplates`, `/Admin/Users`, `/HouseLeader`, `/HouseLeader/Dashboard`, `/HouseLeader/Participants`, `/HouseLeader/Events`, `/Identity/Account/Manage` |
| 25 | Anonymous POST to protected actions is never executed | ✅ | **9/9 → 200 Sign In page (13592–13620 B), no state change**: `/Admin/Tournaments/Create`, `/Admin/Events/Create`, `/Admin/Houses/Create`, `/Admin/Announcements/Create`, `/Admin/Users/Create`, `/Admin/EventTemplates/Create`, `/Admin/Results/Create`, `/HouseLeader/Dashboard/Register`, `/HouseLeader/Dashboard/Unregister` |
| 26 | Non-Development: Developer page/nav unavailable | ✅ | `/Developer` → 404, `/Developer/Index` → 404, `/Admin/Developer`-style routes 404; no Developer link in public nav |
| 27 | Access-denied pages exist and are friendly | ✅ | `/Account/AccessDenied` 200 ("Access Denied — You do not have permission to access this resource…") and `/Identity/Account/AccessDenied` 200 ("Access denied — You do not have access to this resource") |
| 28 | Old route map is gone / admin lives only under `/Admin/*` | ⚠️ info | 404: `/Tournament`, `/Tournament/Create`, `/Event/Create`, `/House/Create`, `/Participant`, `/ClassGroup`, `/EventTemplate`, `/Account/Register`, `/Account/Manage`. Nothing leaks; but see N4 |

---

## 2. What does not work (bugs open after round 3)

| ID | Title | Severity | Area | New? |
|----|-------|----------|------|------|
| **N7** | **House data contradicts itself: 87 participants exist per house participant lists, but every count/aggregate reports 0 and `/House/Results/{id}` says "No members registered for this house"** | **High** | Public data / aggregation | **NEW** |
| **N3** | Open self-registration + duplicate unbranded Identity UI + no register link on the custom login page | **High** | Auth / security | open (R2) |
| **N6** | Legacy dashboard inline scripts still rendered → `ReferenceError: connection is not defined` + 404 `/Home/GetAnnouncements` every 2 min | Medium | Public dashboard | open (R2) |
| **B9** | **REGRESSION: `Content-Security-Policy` header no longer sent** (was present in round 2) | Medium | Security headers | **regressed** |
| **N5** | Public house page publishes the leader's raw account identifier (`admin`, `qa.goose.20261224144241`) | Low | Privacy / display | open (R2, changed) |
| **N8** | With everything at 0 points, all 6 houses display "1st out of 6 houses" (tie ranking) | Low | Public standings | **NEW** |
| **N9** | Intermittent slow first response on `/Result` (18.8 s observed once; 281–485 ms afterwards) | Low | Performance | **NEW** |
| **B8** | Demo DB still has 0 events / results / records / announcements → most data-dependent public checks cannot be exercised | Info / Env | Data | open (R2) |
| **N1/N2** | House Leader redirect loop + site-wide 502s — **status unknown this round** (needs a signed-in leader); no 502s seen in ~60 anonymous requests on 2026-12-25 | **Critical (if still open)** | House Leader / stability | open, untestable now |
| **N4** | Route map move (old routes 404, admin only under `/Admin/*`) | Info | Routing | open (R2) |

### Bugs closed or improved since round 2 (verified anonymously)

| Item | Status |
|---|---|
| B8 (partial) — participant data | **Improved**: 87 participants across 6 houses now render in the public house participant lists |
| N5 (partial) — leader email | **Improved**: the email address is no longer displayed; only a user-name identifier remains (still N5-level) |
| Legacy `/Home/GetAnnouncements`, `/Home/GetLeaderboard` endpoints | **Fixed**: now 404 (but still referenced from the dashboard view → N6) |
| B4/B5/B6/B7/B10 (404 page, 404 routing, 400 page, house filter, privacy link) | **Still fixed** in round 3 |

---

## 3. Bug details

### N7 — Participant data exists but every count, aggregate and house-results page reports zero (High, NEW)

This is the single most visible defect in the round-3 build.

**Observed (2026-12-25 09:39, session `anon`, reproducible on every request):**

1. `/House/Participants/{1..6}` render real participant tables:

| House | Rows | First rows |
|---|---|---|
| 1 Beckford (Red) | **16** | Jamal Baker · Girls · Open; Jill Bane · Girls · Open; Jillet Bane · Boys · Open … |
| 2 Bell (Green) | **14** | Tyrone Adams · Boys · Open; Malik Brown · Boys · Open; Malik Hall · Boys · Open … |
| 3 Campbell (Orange) | **15** | David Adams · Boys · Class 3; David Allen · Boys · Open; Karen Anderson · Girls · Open … |
| 4 Nutall (Purple) | **14** | Diamond Allen · Boys · Open; Darnell Baker · Boys · Open … |
| 5 Smith (Blue) | **14** | Patricia Campbell · Girls · Open; Mary Carter · Girls · Open … |
| 6 Wortley (Yellow) | **14** | Elizabeth Baker · Girls · Open; Tyrone Campbell · Girls · Open … |
| | **87 total** | |

2. The very same houses, one click away, report nothing:

```
GET /House/Results/1
→ "0 Total Members  0 Total Points  0 Event Participations
   Members & Event Participation · All / Boys / Girls / Open
   No members registered for this house"

GET /House/Details/1
→ "Overall Standing 1st out of 6 houses · 0 Total Points
   Division Rankings: Boys 0, Girls 0, Open 0
   Event Results — 0 events · No event results recorded yet"
```

3. The public dashboard tiles report the same zeros: **Events=0, Athletes=0, Results=0, Records=0**, header *"0 / 0 Events Complete"*.

**Why this matters / where to look**

- *"No members registered for this house"* is the giveaway: the **participants exist and belong to the house** (the participant page shows them, and the page is rendered from the house's participant collection), so the house-results view is either querying a **different table/relationship** (e.g. `EventParticipations`/`Registrations` instead of `Participants`), filtering by the active tournament with a different predicate, or reading a **cached/denormalised summary** that was never populated.
- `Athletes=0` on the dashboard is the second query with the same symptom → two independent read paths both returning empty. Most likely candidates, in order:
  1. The house-results action loads `House.Participants` (or `_context.Participants.Where(p => p.HouseId == id && p.TournamentId == activeTournamentId)`) but the seeded participants were created **without** the active `TournamentId` (or with a different one) — the participant list page probably queries by `HouseId` only, which would explain "list works, count doesn't".
  2. A stale cached summary (memory cache / output cache) that was populated when the DB was empty and has not been invalidated after seeding.
  3. `Include()`/projection mismatch so the counted collection is an empty navigation property.
- **Note the interaction with the tournament date:** the active tournament is *Test 25, 23 Dec 2026*, and today is 25 Dec 2026 — worth confirming the seed used the same `TournamentId` as the active one.

**How to verify quickly (with an Admin login or via developer console):**

```sql
-- 1. Are participants attached to the active tournament?
SELECT TournamentId, COUNT(*) FROM Participants GROUP BY TournamentId;

-- 2. Compare with what the house-results page counts (event participations)
SELECT h.Name, COUNT(p.Id) AS Participants, COUNT(ep.Id) AS Participations
FROM Houses h
LEFT JOIN Participants p ON p.HouseId = h.Id
LEFT JOIN EventParticipations ep ON ep.ParticipantId = p.Id
GROUP BY h.Name;
```

**Fix direction:** make the house-results page derive its member list/count from the same source as `/House/Participants/{id}` (single shared query or helper, e.g. `_context.Participants.Where(p => p.HouseId == id && p.TournamentId == activeTournament.Id)`), and re-seed / backfill `TournamentId` on the existing 87 participants. Also add a data-integrity check so *"No members registered for this house"* can never be rendered for a house that has participants in the active tournament.

---

### N3 — Open self-registration + duplicate unbranded Identity UI (High, still open)

The ASP.NET Core Identity default UI is still mapped at `/Identity/Account/*` in parallel with the branded `/Account/*` pages, and registration is still completely open:

| URL | Status | What the anonymous visitor sees |
|---|---|---|
| `/Account/Login` | 200 | Branded *"Sign In — Welcome Back"*, Google button, Privacy Policy link. **No "Register" link anywhere** (`login has register link: False`); the local form posts to `/Account/ExternalLogin?returnUrl=%2FHouse` |
| `/Identity/Account/Login` | 200 | Second, unbranded login page *"Log in — Use a local account to log in."* with links to *Forgot your password?*, *Register as a new user*, *Resend email confirmation* |
| `/Identity/Account/Register` | 200 | Public sign-up: Email / Password / Confirm Password — no invite, no approval, no CAPTCHA |
| `/Identity/Account/ForgotPassword` | 200 | Public reset-request page |
| `/Identity/Account/ResendEmailConfirmation` | 200 | Public |
| `/Identity/Account/Logout` | 200 | Renders *"You have successfully logged out of the application."* to an **anonymous** visitor |
| `/Identity/Account/AccessDenied` | 200 | "Access denied — You do not have access to this resource." |
| `/Identity/Account/Manage` | 302 → `/Account/Login` | Correctly protected |

**Impact**

- Anyone can create an account on the public demo (this is how the round-2 QA account `qa.goose.20261224144241@example.com` was created and then registered as Bell house leader).
- Two different login screens with different copy, layouts and titles ("Sign In - …" vs "Log in - …"); the branded page gives a normal user **no discoverable path to registration**.
- `/Identity/Account/Logout` returning a 200 "logged out" page to anonymous visitors is confusing and is a leftover of the default UI.
- Email confirmation is not enforced in this deployment (round 2 showed the confirmation link rendered on-screen because no mailer is configured).

**Fix:** pick one auth surface. Either (a) remove the `MapDefaultIdentityUI`-style mapping and keep the branded `/Account/*` pages, or (b) scaffold the Identity pages into the app so they use the branded layout, and add `RequireConfirmedAccount` + a real mailer. In a non-Development environment, remove or admin-gate the Register page (self-registration should be invite-driven). Add a "Register" link to the branded login page if registration is intended to stay.

---

### N6 — Legacy dashboard inline scripts still rendered (Medium, still open)

`/js/dashboard.js` is correct and complete, but the dashboard view *also* renders three legacy inline blocks. From the served `GET /` (19 592 B) on 2026-12-25:

```html
<script>
// Auto-refresh announcements every 2 minutes
setInterval(function() {
  $.get('/Home/GetAnnouncements', function(data) { $('#announcements').html(data); });
}, 120000);
// SignalR connection for real-time updates
connection.on("ReceiveAnnouncement", function () { $.get('/Home/GetAnnouncements', ...); });
</script>
<script>
// SignalR connection for real-time updates
connection.on("ReceiveEventUpdate", function (eventName, status) { ... });
</script>
<script>
// SignalR connection for real-time updates
connection.on("ReceiveResult", function () { $.get('/Home/GetLeaderboard', ...); });
</script>
```

Measured on the served page: `HubConnectionBuilder` = **0** in HTML, `connection.` = **4**, `/Home/Get` = **3**, `setInterval` = **1**, `dashboard.js` included = 1 (cache-busted `?v=mleZpX7s8MS_kCleda4FZZHek_B7jpTQSnBu2RqT_Sg`). `/Home/GetAnnouncements` and `/Home/GetLeaderboard` are now **404**.

Because `dashboard.js` wraps its `const connection = new signalR.HubConnectionBuilder()…` in an IIFE, `connection` is **not global**; every inline `connection.on(...)` therefore throws **`ReferenceError: connection is not defined`** at page load (3 console errors) and never registers. The surviving `setInterval` still fires a request to `/Home/GetAnnouncements` → **404 page HTML injected into `#announcements`** every 2 minutes (the element id no longer exists, so the DOM damage is currently avoided, but the wasted request and console noise remain). The dead `$('.list-group').html(data)` handler remains as a landmine that would overwrite both the leaderboard **and** the Quick Links list if re-enabled.

**Fix:** delete the three legacy inline `<script>` blocks from the dashboard view; leave only `<script src="~/js/dashboard.js" …>`. Also remove the now-404 `/Home/Get*` references from any other view (only `/` has them today).

---

### B9 (regression) — `Content-Security-Policy` header no longer sent (Medium)

Round 2 reported CSP as fixed. On 2026-12-25 the header is **absent** from every response checked — `/`, `/House`, `/Event`, `/Result`, `/Record`, `/Announcement`, `/Update`, `/Dashboard/Privacy`, `/Account/Login`, `/Identity/Account/Login`, and the 404 page (verified both with the HttpClient harness and with `curl -D -`).

Current header set on `/` (unchanged otherwise):

```
Strict-Transport-Security: max-age=2592000
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: camera=(), geolocation=(), microphone=()
Server: Kestrel
```

Round 2's value (for reference, so it can be restored):

```
Content-Security-Policy: default-src 'self'; base-uri 'self'; object-src 'none';
frame-ancestors 'none'; form-action 'self'; img-src 'self' data: https:;
style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net;
script-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://cdnjs.cloudflare.com;
connect-src 'self' https: wss:.
```

**Likely cause:** the CSP was applied conditionally (e.g. `if (env.IsDevelopment())` inverted, a config flag, or in middleware that runs before `UseHttpsRedirection`/`UseStaticFiles`) and the redeploy changed the condition or the configuration value (`Csp:Enabled`, `SecurityHeaders:EnableCsp`, …). Check `Program.cs` / middleware order and the App Service application settings diff between the two deployments.

---

### N5 — Leader identifier shown on the public house page (Low, changed)

`/House/Details/1` → *"House Leaders — **admin**"*; `/House/Details/2` → *"House Leaders — **qa.goose.20261224144241**"*; houses 3–6 → *"No house leaders assigned"*.

Round 2's personal email address is gone (good), but the raw account identifier — and in one case a test-account user name created by this audit — is now published to anonymous visitors. **Fix:** render a display name (`House Leader`, or a `DisplayName` field if one is wanted), never the user name/email. The "No house leaders assigned" fallback for houses 3–6 is correct and should be kept.

---

### N8 — Tie ranking shows every house as "1st out of 6" (Low, NEW)

With all houses on 0 points, all six house details pages report the identical text:

```
/House/Details/1..6  →  "Overall Standing  1 st out of 6 houses  0 Total Points"
```

All six houses tied for first is arguably correct tie semantics, but presenting it as six separate "1st out of 6" standings (and rendering `1 st` with a space before the ordinal suffix) is misleading on a public page. **Fix:** either show "—" / "No standings yet" when total points across the tournament are 0, or show the shared rank explicitly as "Tied 1st of 6", and fix the `1 st` ordinal spacing (likely `@Standing @suffix` in the Razor view where `suffix` has a leading space).

---

### N9 — One slow `/Result` response (Low, NEW)

In the 09:20 pass of this round, `GET /Result` took **18 792 ms** once; the next call was 285 ms. In the 09:39 pass, `/Result` took 356 ms, then 281 / 354 / 485 ms; `/` 1065 ms then 295 / 619 ms. No other request exceeded 1.1 s.

**Interpretation:** most likely an Azure App Service **cold start** (first request after the worker woke) rather than a per-request defect — `/Result` is the page that aggregates results/records/points, so it would be the slowest to warm the EF query plan. **Action:** confirm against App Service metrics (CPU/working set) for 09:20; if it recurs on warm requests, profile the results query (add indexes on `Result.EventId`, `Result.TournamentId`).

---

### B8 — Demo DB still missing events, results, records and announcements (Info / Env)

Round 3 data: **6 houses, 87 participants, 0 events, 0 results, 0 records, 0 announcements.**

Public checks that consequently cannot be confirmed (the pages and forms render, but there is nothing to filter, sort, page, link to or refresh):

- Events list rows, schedule/status values, Event details, previous/next navigation.
- Result rows, Result detail → house/event links, podium/points statistics.
- Record rows, record → event links, existing/new counts.
- Announcement list ordering and Announcement details.
- Live update stream contents, leaderboard contents, points standings.
- Public consequence of the empty `category` / `eventId` (Results) and `category` / `year` (Records) dropdowns — these are almost certainly **data-driven** rather than a code bug, but they cannot be distinguished from a bug until events/results/records exist.

**Note for the next round:** seeding events + results would immediately unblock ~10 of the 12 ⚠️ items above, and would also re-expose N7's aggregates (a house with 1 result should show non-zero points end-to-end).

---

### N1 / N2 — House Leader redirect loop and site-wide 502s (Critical, NOT retested this round)

Both were found in round 2 with a signed-in House Leader account and cannot be re-probed anonymously (all `/HouseLeader*` routes return `302 → /Account/Login?ReturnUrl=…` for anonymous visitors, which is correct).

- **N1:** `/HouseLeader` → 302 `/HouseLeader/Dashboard/Select` → 302 `/HouseLeader` → … ending in HTTP 502. Reported from round 2 with the exact chain; still to be re-confirmed with a leader login.
- **N2:** whole-site 502s at 14:44, 15:45, 15:47 on 2026-12-24 with sessions invalidated after recovery. **Not observed in round 3** (~60 anonymous requests, 09:20–09:45, all answered, no 502s, no timeouts).

**Keep both open** until re-tested with a House Leader account (and, for N2, until the App Service logs for 2026-12-24 14:44/15:45/15:47 are reviewed — recycle vs. crash, and whether Data Protection keys are persisted).

---

### N4 — Route map (Info, unchanged)

Verified from the anonymous side: the old public-facing routes are gone (**404**): `/Tournament`, `/Tournament/Create`, `/Event/Create`, `/House/Create`, `/Participant`, `/ClassGroup`, `/EventTemplate`, `/Developer`, `/Developer/Index`, `/Account/Register`, `/Account/Manage`. Admin functionality lives only under `/Admin/*` (all 302 → login) and the leader portal only under `/HouseLeader/*` (302 → login).

Nothing leaks and the 404s use the branded page. Two open questions for the credential round: where are the **Class Groups** admin pages, and whether the **Developer** page exists in any non-Development environment (currently 404, which matches the checklist's requirement for non-Development).

---

## 4. Public-page details worth knowing for the next round

- Dashboard script references (anonymous, `/`): `/lib/jquery/dist/jquery.min.js`, `https://cdn.jsdelivr.net/npm/bootstrap@5.3.8/dist/js/bootstrap.bundle.min.js`, `https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/7.0.5/signalr.min.js`, `/js/site.js?v=hRQyftXiu1lLX2P9Ly9xa4gHJgLeR1uGN5qegUobtGo` (229 B), `/js/dashboard.js?v=mleZpX7s8MS_kCleda4FZZHek_B7jpTQSnBu2RqT_Sg` (1181 B).
- Static assets resolve: `/css/site.css` 200 (4916 B), `/js/site.js` 200, `/js/dashboard.js` 200, `/lib/bootstrap/dist/css/bootstrap.min.css` 200 (162717 B), `/favicon.ico` 200 (206997 B).
- Application Insights is injected client-side (the `appInsightsSDK` bootstrap snippet is the 4th inline script on every page) — that is the only third-party inline script besides the CDN ones.
- The public nav exposes **"House Leader Portal" → `/HouseLeader`** to anonymous visitors (it correctly 302s to login). Item 17 of the checklist (role-gated navigation) is therefore ⚠️ rather than ✅ for the anonymous case.
- `/Account/Login` has **no register link**; the local login form posts to `/Account/ExternalLogin?returnUrl=%2FHouse` — i.e. the branded page uses the external-login action even for local credentials. Worth a look in the credential round.

---

## 5. Out of scope this round (deferred until accounts are supplied)

Per the instruction for this round, **no authenticated checks were performed**. The following are all still unverified, and the previous evidence for them is from round 2 (marked "re-probe with credentials"):

**House Leader area (19 items):** registration as a leader, duplicate-registration guard, house selection, NotAllowed/registration path, dashboard contents, no-active-tournament handling, unregister, participant list scoping/ordering, add/edit/delete participant, age calculation from the tournament age date, validation feedback, cross-house access denial, event list/registration counts, event details, eligible-vs-registered separation, register/unregister participant, duplicate-registration prevention, cross-house registration prevention, per-house limit, division/class-group eligibility.

**Admin area (29 items):** dashboard counts and refresh cache, tournament CRUD/activate/publish standings/age-date defect, houses CRUD + leader assignment, participant filters/CRUD, event CRUD/status/details, result entry and finalize, event-template list/filters/CRUD/import, class groups, results CRUD, announcements CRUD/preview/Markdown safety, SignalR propagation of admin changes, and the four Development-only tool checks.

**Cross-area items needing writes:** result entered in Admin reflected in House Leader + public views; event registration made by a leader visible to Admin result entry; sign-in/sign-out/password-change completion redirects with a real session; role-gated navigation for signed-in users; antiforgery rejection on all anonymous-unreachable forms.

**What is needed to finish:** one Administrator account, and one account that can act as a House Leader (or permission to self-register one for the test). Note that `/Identity/Account/Register` is still open, so a test leader account can be created without admin help — but the Administrator area cannot.

---

## 6. Public checklist item-by-item status (round 3)

| Checklist item (public-scope) | Status | Evidence |
|---|---|---|
| Dashboard loads current tournament summary data: overall/division leaderboards, counts, announcements, update stream | ⚠️ | Renders all five blocks, but every value is 0 while 87 participants exist (N7) |
| Dashboard gracefully handles no active tournament or no data | ⚠️ | No-data path is good and explicit; no-active-tournament path cannot be exercised |
| Announcement, result/score and event-status changes made in Admin are reflected live | 🔒 | Needs Admin |
| Announcements and update-stream refresh endpoints return current content and recover from a SignalR disconnect | ⚠️ | Partials 200 with content (720/3054/492 B), `/SportsHub/negotiate` 200; reconnect behaviour needs a live change to observe |
| Events list shows active-tournament events with schedule/status and links to details | ⚠️ | Page + All/Upcoming/Completed filter buttons render; "No events found" (B8) |
| Event details show event data/results and previous/next navigation works at both ends | 🔒 | No events exist (B8) |
| Houses list shows every house; house details show active-tournament standings/results and link to participants and results | ✅ | 6 houses; `/House/Details/1` has standing, division rankings, leader, overall leaderboard, event results; "View Members" / "View Results" links resolve. Tie-ranking cosmetic issue N8 |
| House participant and results pages show the selected house only and link back correctly | ❌ | Participants pages correct (16/14/15/14/14/14, house-scoped, back links). **Results pages fail: "0 Total Members … No members registered for this house" (N7)** |
| Results list supports every supplied filter and reset, reports summary statistics, links to details | ⚠️ | 4 stat tiles, 5 filters + reset, invalid query values handled; `category`/`eventId` empty (B8); no rows to link |
| Result detail links correctly to its house and event | 🔒 | No results (B8) |
| Records list supports filters and reset, reports existing/new/total counts, links to record details | ⚠️ | 3 counters, 5 filters incl. New-only/Existing-only + reset; `category`/`year` empty (B8) |
| Announcement list displays enabled announcements in expected order; details open | ⚠️ | Empty state only ("No Active Announcements"); no data (B8) |
| Updates page displays recent updates and refreshes its feed | ⚠️ | Renders "No updates yet", own SignalR connection + auto-refresh; no data (B8) |
| All public navigation links work for an anonymous user (Dashboard, Houses, Events, Results, Records, Announcements, Updates, Privacy) | ✅ | All 8 + "View All" + Privacy + House Leader Portal resolve (200 / 302-to-login as appropriate) |
| A missing public item returns a safe not-found/error page without internal details | ✅ | 23/23 probes → branded 404, 8632 B, no stack trace/route/exception text |
| Sign-in, sign-out, access-denied and password-change paths redirect to the requested public page after completion | ⚠️ | Anonymous-observable part only: login form carries `ReturnUrl`; `/Account/AccessDenied` 200; `GET /Account/Logout` 405, anonymous `POST` 400 — both use the friendly 400/405 page. Completion redirects need a session |
| Administrator and House Leader navigation is shown only to users with the appropriate authenticated role/access | ⚠️ | Anonymous nav shows no Admin link; the **"House Leader Portal" link is visible to anonymous visitors** (it 302s to login). Signed-in role gating needs credentials |
| Every state-changing form rejects a missing or invalid anti-forgery token | ✅ (partial coverage) | `POST /Account/Login` and `POST /Account/Logout` without a token → 400 page. All other forms are behind login (deferred) |
| Forms and links remain usable on mobile-sized screens | ⚠️ | Viewport meta, Bootstrap 5.3.8 grid, navbar toggler present; no browser available to render |
| A result entered in Admin is visible in the House Leader and public views consistently | 🔒 | Needs Admin + data |
| An event registration made by a House Leader is visible to Admin result entry and public views | 🔒 | Needs Admin + data |
| Authentication and authorization prevent anonymous or incorrectly privileged users from performing House Leader/Admin actions | ✅ | 15/15 protected GETs → 302 login with ReturnUrl; 9/9 anonymous POSTs → Sign In page, nothing executed |
| Errors are user-friendly, no unhandled exception page is shown, server log contains the relevant error | ⚠️ | 404/400/405 pages are excellent; but 3 console `ReferenceError`s per dashboard load (N6), six houses tied at "1st" (N8), and the empty-vs-87-participants contradiction (N7) |
| In non-Development environments, the Developer navigation/page is unavailable | ✅ | `/Developer` 404, `/Developer/Index` 404, no nav link |
| Security headers | ❌ | CSP missing (regression, B9); HSTS / nosniff / X-Frame-Options / Referrer-Policy / Permissions-Policy present |

**Round-3 public totals:** **6 ✅ · 12 ⚠️ · 1 ❌ · 5 🔒** (24 public-scope rows; the 50 remaining checklist items need an authenticated account).

---

## 7. Suggested fix order

1. **N7** — make house results/counts agree with the participant lists (and fix the dashboard Athletes/Events counts). Highest-visibility defect on the public site and the one that makes the seeded data look broken.
2. **B9 regression** — restore the `Content-Security-Policy` header (diff `Program.cs`/app settings against the round-2 deployment).
3. **N3** — close open self-registration and consolidate the duplicate Identity UI so anonymous visitors see exactly one login screen (and add a Register link if self-registration is intended).
4. **N6** — delete the three legacy inline dashboard script blocks; keep `/js/dashboard.js` only.
5. **B8** — seed events + results so the remaining ⚠️ public items (and N7's aggregates) can actually be exercised.
6. **N5 / N8 / N9** — display-name instead of raw user identifier; drop the "1st out of 6" tie rows (or render "Tied 1st") and fix the `1 st` ordinal spacing; check the 18.8 s cold start against App Service metrics.
7. **N1 / N2** — re-test with a House Leader login; review App Service logs for 2026-12-24 14:44 / 15:45 / 15:47 and persist Data Protection keys.
8. **Credentials** — supply one Administrator account (and a leader account) to finish the remaining 50 checklist items; also confirm which environment this deployment is (Development vs Production) for the Developer-page checks.

---

## 8. Clean-up note

Round 2 created a test account via the open `/Identity/Account/Register` page: **`qa.goose.20261224144241@example.com`** (user name `qa.goose.20261224144241`), and registered it as **Bell (house 2) house leader**. It is still present in the round-3 build — `/House/Details/2` publicly displays it as the Bell house leader. **Delete that user and its HouseLeader row** to restore the demo to its original state.

---

**Artefacts:** `C:\Users\silve\Documents\Goose\SportsDayManager\verify\`

- `lib.ps1` — HTTP harness (`Invoke-Site -Path -Session [-Method GET|POST|HEAD|DELETE|PUT|PATCH] [-Form @{k=v}] [-RawBody s] [-ContentType s] [-MaxRedirect n] [-NoRedirect] [-Save] [-SaveName s] [-Headers h]` → `Path/Status/Location/Content/Error/FinalUri/Headers`; cookies per session in `cookies-<name>.json`; helpers `Get-MainText`, `Get-Inputs`, `Get-AntiforgeryToken`, `Get-Links`, `Get-Forms`, `Get-Title`)
- `audit3.ps1` — round-3 sweep, sections A–J (page availability + timing, dashboard wiring, houses/leaders, filters, 404/400 probes, protected GET/POST, partials + SignalR, auth pages, misc)
- `audit3b.ps1` — per-house participant lists and table HTML, house-results text, repeat timings, Event filter buttons
- `audit3c.ps1` — main-text dumps of `/House/Details/1`, `/House`, `/`, `/Result`
- `audit3d.ps1` — inline-script dumps for `/`, `/Update`, `/Result`, `/Event`, `/House`; response headers; static-asset probes
- `audit3e.ps1` — CSP presence per page, nav href inventory, leader lines per house, participants-vs-results consistency matrix, `/js/dashboard.js` source
- `audit3f.ps1` — logout verbs (405/400), 400/404 page text, 87-participant total, pager check
- `audit3g.ps1` — standings line per house, select option labels, duplicate-name check
- `out\audit3-run.txt`, `out\audit3b-run.txt`, `out\audit3c-run.txt`, `out\audit3d-run.txt`, `out\audit3e-run.txt`, `out\audit3f-run.txt`, `out\audit3g-run.txt` — raw round-3 output
- `retest1..24.ps1`, `out\*.html`, `out\*.js`, `cookies-*.json` — round-1/round-2 evidence, kept for comparison
