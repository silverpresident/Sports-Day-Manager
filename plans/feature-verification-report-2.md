# Feature Verification Report — St Jago High School Sports Day (demo site)

**Round 2 (re-test after redeploy)**

- **Site:** https://stjago-sportsday-demo-hvgvgsgbe4e0bsfz.eastus2-01.azurewebsites.net/
- **Round 1:** 2026-12-24 12:29–13:25 (America/New_York)
- **Round 2 (this report):** 2026-12-24 14:39–15:50 (America/New_York) — site had been redeployed with fixes between the two rounds
- **Method:** HTTP-level testing (PowerShell + HttpClient cookie sessions), HTML/JS inspection, route probing. No GUI browser.
- **Accounts used in round 2:**
  - anonymous
  - **self-registered QA account** created via the newly exposed Identity UI: `qa.goose.20261224144241@example.com` (password known to tester), email confirmed via the on-screen confirmation link, then registered through the House Leader portal as **Bell** house leader.
  - *No Administrator account was available* (still blocked: the QA account is redirected to `/Account/AccessDenied` for all `/Admin/*` routes).
- **Database state:** active tournament **"Test 25" (23 Dec 2026)** — 6 houses, **0 events, 0 participants, 0 results, 0 records, 0 announcements**; house 1 (Beckford) leader = `silverpresident@gmail.com`, house 2 (Bell) leader = QA account (created during this test).
- **Site availability during round 2:** the whole site returned **HTTP 502** for anonymous requests at ~14:44–14:46, ~15:45 and ~15:47 (see N1/N2).

Legend: ✅ works · ❌ bug · ⚠️ partial / needs data · 🔒 blocked (needs Admin login)

---

## 0. Round-2 headline

| | Round 1 | Round 2 |
|---|---|---|
| Bugs open | 10 (B1–B10) | 6 remaining + **4 new** (N1–N4) |
| Checklist items verified | 5 ✅ / 10 ⚠️ / 3 ❌ / 57 🔒 | 12 ✅ / 11 ⚠️ / 8 ❌ / 43 🔒 |
| Worst finding | public dashboard injects Sign-In page | **House Leader portal enters an infinite redirect loop and the site 502s (N1/N2)** |

### Fixes confirmed in round 2 (round-1 bugs closed)

| Round-1 bug | Status now | Evidence |
|---|---|---|
| **B4** 404 returned empty body | ✅ **Fixed** | `GET /House/Details/9999` → 404 with an 8 632-byte branded page: *"Page Not Found — The page you requested does not exist or may have moved. Return to Dashboard"* |
| **B5** unknown URLs redirected to Sign In | ✅ **Fixed** | `/some-nonexistent-page`, `/robots.txt`, `/Error`, `/Home/Privacy` now return the 404 page (were 302 → `/Account/Login`) |
| **B6** antiforgery 400 had empty body | ✅ **Fixed** | `POST /Account/Login` without token → 400 + page *"We couldn't process your request…"* (8 707 bytes) |
| **B9** missing security headers | ✅ **Fixed** | Now sent: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Content-Security-Policy` (default-src 'self'; frame-ancestors 'none'; …), plus existing `Strict-Transport-Security` |
| **B10** login page Privacy wasn't a link | ✅ **Fixed** | Login page now reads *"By signing in, you acknowledge our Privacy Policy."* with a real link |
| **B3** house leader shown as raw GUID | ✅ **Fixed (content changed)** | `/House/Details/1` now shows `silverpresident@gmail.com` instead of `1c41658a-…`. *(Note: it now exposes a personal email address on a public page — see N5.)* |
| **B7** House filter empty on Results | ✅ **Fixed** | `/Result` `houseId` `<select>` now has 6 house options (Beckford…Wortley). `category`, `eventId`, `year` still have no options because there are no events/results/records yet |
| **B1/B2** dashboard used auth-only `/Home/Get*` + two SignalR connections | ⚠️ **Half fixed** | New `/js/dashboard.js` (single connection, correct `/Dashboard/GetAnnouncements|GetUpdates|GetLeaderboard`, 2-min interval) is loaded — but the **old inline scripts are still rendered in the page** (see N6) |

### New findings in round 2

| ID | Title | Severity |
|----|-------|----------|
| **N1** | House Leader portal is an **infinite redirect loop** (`/HouseLeader` ↔ `/HouseLeader/Dashboard/Select`) for a registered house leader, ending in **502** | **Critical** |
| **N2** | **Site-wide 502 outages** (whole app including `/`) at 14:44, 15:45, 15:47, and users are **logged out** after recovery | **Critical** |
| **N3** | **Open self-registration** exposed through ASP.NET Identity default UI (`/Identity/Account/*`), duplicate/unbranded auth pages, email confirmation link shown on screen, dev text exposed | High |
| **N4** | Admin routes moved to `/Admin/*`; old routes (`/Tournament`, `/Event/Create`, `/House/Create`, `/Account/Manage`, …) now **404**; `/Developer` now **404** | Medium / Info |
| **N5** | Public house page exposes the leader's **email address** | Low |
| **N6** | Legacy dashboard inline scripts remain: `connection is not defined` **ReferenceError** + a 404 request to `/Home/GetAnnouncements` every 2 minutes | Medium |
| **B8** | Demo DB still empty (0 events/participants/results/records/announcements) — most data-dependent checks still cannot be exercised | Env |

---

## 1. What works (verified in round 2)

### Public area (anonymous)
| # | Check | Result |
|---|-------|--------|
| 1 | Public nav (Dashboard, Houses, Events, Results, Records, Announcements, Updates, Privacy) — all 200, correct titles | ✅ |
| 2 | Dashboard renders tournament header (Test 25, 23 Dec 2026, "0 / 0 Events Complete"), 4 stat tiles, announcements / updates / leaderboard / quick links | ✅ (empty data) |
| 3 | Empty states: "No active announcements", "No updates yet", "No points recorded yet", "No events found", "No Results Found", "No Records Found", "No Active Announcements" | ✅ |
| 4 | Houses list (6 houses) + House Details/participants/results pages; each links back correctly; standings/leaderboard render | ✅ |
| 5 | Results page: 4 stat tiles, full filter form, reset link; Division/Class/House options now present; invalid query values (`division=99`, `page=999`) handled gracefully | ⚠️ (Category/Event empty, no data) |
| 6 | Records page: 3 counters, full filter form (incl. New-only/Existing-only), reset | ⚠️ (Category/Year empty, no data) |
| 7 | Events, Announcements, Updates pages render | ✅ (no data) |
| 8 | Missing items → **404 page** with "Return to Dashboard" link, no internal details (`/House/Details/9999`, `/Event/Details/9999`, `/Result/Details/9999`, `/Announcement/Details/9999`, `/House/Participants/9999`, `/House/Results/9999`, `/House/Details/abc`, `/House/Details/0`, `/Event/Details/-1`) | ✅ |
| 9 | Unknown URLs → **404 page** (`/some-nonexistent-page`, `/robots.txt`, `/Error`, `/Home/Privacy`) | ✅ |
| 10 | Public partial endpoints `/Dashboard/GetAnnouncements` (720 B), `/Dashboard/GetLeaderboard` (492 B), `/Dashboard/GetUpdates` (3 054 B) return 200 partial HTML for anonymous | ✅ |
| 11 | SignalR hub `/SportsHub` negotiates anonymously (200, WebSockets/SSE/Long-Polling), `withAutomaticReconnect()` configured in `/js/dashboard.js` | ✅ (hub reachable; reconnect not exercised) |
| 12 | `/Update` and `/Announcement` auto-refresh (reload every 2 min) and have their own SignalR connection | ✅ |
| 13 | Security headers (CSP, X-Frame-Options, nosniff, Referrer-Policy, HSTS); `http://` → 301 → `https://` | ✅ |
| 14 | Anonymous access control: `/Admin` and `/Admin/*` (Events, Houses, Participants, Results, Announcements, EventTemplates, Users, Tournaments), `/HouseLeader`, `/Identity/Account/Manage` all 302 → `/Account/Login?ReturnUrl=…` | ✅ |
| 15 | Anonymous POST to protected routes is not executed (redirect to login) | ✅ |
| 16 | Login form carries antiforgery token; missing token → **400 page** (friendly message) | ✅ |
| 17 | Wrong credentials → "Invalid login attempt." (stays on Sign In page) | ✅ |
| 18 | `/Account/AccessDenied` friendly page (Home + Sign In links); Identity `/Identity/Account/AccessDenied` also exists | ✅ |
| 19 | Mobile: viewport meta, Bootstrap 5.3.8 responsive grid, navbar toggler present | ⚠️ markup-level only |

### Signed-in (non-admin) account — new in round 2
| # | Check | Result |
|---|-------|--------|
| 20 | Self-registration works end-to-end: `/Identity/Account/Register` → confirm email → `/Identity/Account/Login` → signed in | ✅ (but see N3) |
| 21 | Signed-in nav shows House Leader Portal + Profile (`/Identity/Account/Manage`), no Sign In, no Admin link | ✅ |
| 22 | Non-admin hitting `/Admin` (and all `/Admin/*`) → 302 `/Account/AccessDenied?ReturnUrl=…` | ✅ |
| 23 | Sign-in redirect to requested page: `POST /Account/Login?returnUrl=/House` with valid credentials → lands on `/House` | ✅ |
| 24 | Signed-in non-leader hitting `/HouseLeader` → 302 `/HouseLeader/Dashboard/NotAllowed` — friendly "Access Not Allowed … you must be registered as a house leader" page; links to Dashboard/HouseLeader/Events/Participants/Profile; has working **Log out** POST form with antiforgery token | ✅ |
| 25 | House Leader registration page `/HouseLeader/Dashboard/Register` — "Register as House Leader", house dropdown (Beckford…Wortley), Register + Cancel; POST creates the assignment | ✅ (but see N1) |
| 26 | Duplicate registration prevented: after registering, `GET /HouseLeader/Dashboard/Register` → 302 `/HouseLeader` | ✅ |
| 27 | `/Account/Login` (custom page) still works and honours `ReturnUrl`; `/Identity/Account/Login` also works for the same account | ✅ (two parallel login UIs — N3) |
| 28 | `/Identity/Account/Manage` (Profile) loads for signed-in user | ✅ |
| 29 | `/Account/Logout` is POST-only (GET → 405 "Request Error" page — layout uses a POST form with antiforgery token) | ✅ |
| 30 | Inline dashboard/announcement/update scripts: `/Update` and `/Announcement` still create their own SignalR connection and work | ✅ |

---

## 2. What does not work (bugs)

| ID | Title | Severity | Area |
|----|-------|----------|------|
| N1 | House Leader portal redirect loop: `/HouseLeader` → `/HouseLeader/Dashboard/Select` → `/HouseLeader` → … (for a registered leader), ending in HTTP 502 | **Critical** | House Leader portal |
| N2 | Whole-site 502 outages observed repeatedly; sessions invalidated afterwards | **Critical** | Platform / stability |
| N3 | Open self-registration + duplicate unbranded Identity auth UI + dev email-sender text + on-screen email confirmation link | High | Auth / security |
| N6 | Legacy dashboard inline scripts remain: `ReferenceError: connection is not defined` + 404 polling of `/Home/GetAnnouncements` every 2 min | Medium | Public dashboard |
| N4 | Old routes (`/Tournament`, `/Event/Create`, `/House/Create`, `/Participant`, `/ClassGroup`, `/EventTemplate`, `/Account/Manage`, `/Developer`, …) now 404; admin lives under `/Admin/*` only | Medium | Routing |
| N5 | Public House Details page shows the leader's personal **email address** | Low | Privacy/UX |
| B8 | Demo DB empty (0 events, 0 participants, 0 results, 0 records, 0 announcements) | Info/Env | Data |

---

## 3. Bug details

### N1 — House Leader portal is an infinite redirect loop for a registered house leader (Critical)

**Steps that reproduce (as a signed-in user that has registered as a house leader):**
1. `GET /HouseLeader/Dashboard/Register`, POST `houseId=2` (Bell) + antiforgery token → registration accepted (the following requests show the assignment persisted).
2. Now go to `/HouseLeader` or `/HouseLeader/Dashboard`.

**Observed chain (session `qa6`, 2026-12-24 15:47):**

```
0: GET /HouseLeader                        -> 302  Location: /HouseLeader/Dashboard/Select
1: GET /HouseLeader/Dashboard/Select      -> 302  Location: /HouseLeader
2: GET /HouseLeader                        -> 502  (site returns Bad Gateway)
```

Also observed (session `qa5`, 15:45):
```
GET /HouseLeader/Dashboard          -> 302 /HouseLeader/Dashboard/Select
GET /HouseLeader/Dashboard/Select   -> 302 /HouseLeader
```
and in round-1-style probe of the same session:
```
GET /HouseLeader/Dashboard/Select   -> 302 /HouseLeader
```

**Impact:** a user who registers as a house leader can never reach the portal: the browser loops (Chrome: `ERR_TOO_MANY_REDIRECTS`) and the repeated requests appear to knock the app over — within a couple of iterations every URL on the site (including `/`) starts returning **HTTP 502** for ~1–2 minutes (see N2).

**Where it's wrong (likely):** the "Select house" page (`GET /HouseLeader/Dashboard/Select`) redirects to `/HouseLeader` whenever the user has no *currently selected house*, while `/HouseLeader` (or `Dashboard/Index`) redirects to `/HouseLeader/Dashboard/Select` whenever the user has no selected house — a mutual redirect. The registered house leader record exists (Bell), but the "selected house" state (session/cookie/claim or `SelectedHouseId`) is not being persisted/read after the registration POST, so both guards keep firing.
**Fix:** after a successful registration POST set the selected house (and redirect to `/HouseLeader/Dashboard`), and make the Select page render its form (GET) instead of redirecting when nothing is selected; add a `returnUrl`/guard flag so the two redirects cannot bounce. Also add a sanity fallback: if a user has exactly one permitted house, auto-select it.

**Cleanup note:** my QA account `qa.goose.20261224144241@example.com` is now registered as Bell house leader in the demo DB. Delete that `HouseLeader` row / user to return the demo to its previous state.

---

### N2 — Site-wide 502 outages and session loss (Critical)

**Observed:** during round 2, anonymous requests to `/` returned:
- 14:44–14:46 — 502 for ~2 min (immediately after the house-leader registration POST),
- 15:45–15:46 — 502 / timeouts,
- 15:47 — 502 again right after hitting `/HouseLeader` (loop, N1),
- recovered spontaneously each time (200 within 60–90 s).

**Evidence:** `curl` root: 502 at 14:44, 14:45; `200` at 14:45:36; 502 at 15:45:22 (from harness), 15:47, 15:49 (timeout), 200 at 15:49:39.

**Side effect:** after each recovery, previously authenticated sessions were no longer valid — the QA session that was signed in at 14:47 got `302 /Account/Login` at 15:41, and a fresh login at 15:41 was again invalid at 15:44. This suggests the app process restarts (or the ASP.NET Core Data Protection key ring is in-memory/not persisted), so every cookie is invalidated on recycle.

**Likely cause:** the App Service worker is restarting. Either (a) the redirect loop (N1) exhausts/overloads the worker and App Service recycles, or (b) an unhandled exception in a background service/thread terminates the process (in .NET an unhandled exception on a background thread kills the process by default), or (c) the app is being redeployed repeatedly (if so, ignore).
**What to do:**
1. Check the App Service **Application logs / Event Log / "Die" events** for the exact times above (14:44, 15:45, 15:47) to confirm recycle vs. crash and get the exception.
2. Fix N1 first — it is the only action in round 2 that reliably precedes the outage.
3. Persist Data Protection keys (`services.AddDataProtection().PersistKeysToFileSystem(...)` / Azure Blob / Key Vault) so restarts don't sign everyone out.

---

### N3 — Open self-registration + duplicate Identity UI + on-screen confirmation link (High)

**New in round 2:** the ASP.NET Core Identity default UI is mapped at `/Identity/Account/*`:

| URL | Status | Notes |
|---|---|---|
| `/Identity/Account/Register` | 200 | Public sign-up: Email / Password / Confirm Password. Also "Register with Google". **No invite, no approval** |
| `/Identity/Account/Login` | 200 | Second login page ("Log in — Use a local account to log in") — unbranded Identity look, different from the custom `/Account/Login` |
| `/Identity/Account/ForgotPassword` | 200 | Public |
| `/Identity/Account/ConfirmEmail` | 200 | Confirms via userId+code token |
| `/Identity/Account/Manage` | 302 → `/Account/Login` when anonymous; 200 Profile when signed in |
| `/Identity/Account/Logout` | 200 | Identity default log-out page |
| `/Identity/Account/AccessDenied` | 200 | "Access denied — You do not have access to this resource." |

**Evidence — registration result page (no mailer configured):**

```
Register confirmation
This app does not currently have a real email sender registered, see these docs for how to
configure a real email sender. Normally this would be emailed: Click here to confirm your account
```

- The **"Click here to confirm your account"** link (containing `userId` + `code`) is rendered on screen. I used it to confirm my QA account and then logged in.
- The developer-facing sentence *"This app does not currently have a real email sender registered…"* is shown to end users.

**Impact:**
- Anyone can create an account on the demo site (this is how this round got a signed-in session).
- Any account can be confirmed without email access because the confirmation link is displayed.
- Two parallel auth UIs (`/Account/Login` branded, `/Identity/Account/Login` default) with different copy and layout; the custom login page has **no link to Register**, so normal users would never find the Identity pages.

**Fix options:** in non-Development, either disable public registration (remove the Register page, or gate it to an admin invite flow), configure a real email sender and set `RequireConfirmedAccount`, scaffold the Identity pages into the app (so they use the branded layout), or remove the Identity UI mapping in favour of the existing custom `Account` controller. Also make the custom login page link to registration (or remove the duplicate UI) so there is one entry point.

---

### N6 — Legacy dashboard inline scripts still present after the `dashboard.js` fix (Medium)

**What was added (good):** `/js/dashboard.js` (v `mleZpX7s…`) — a single `HubConnectionBuilder` on `/SportsHub`, handlers `ReceiveAnnouncement` → `/Dashboard/GetAnnouncements`, `ReceiveUpdate` → `/Dashboard/GetUpdates`, `ReceiveResult` → leaderboard+updates, plus one `setInterval` every 120 s; and a privacy-linked login page; and `/Home/GetAnnouncements` + `/Home/GetLeaderboard` were **removed** (now 404).

**What was left in the page** (`GET /`, 19 592 bytes) — three inline `<script>` blocks still reference the old wiring:

1. `setInterval(function() { $.get('/Home/GetAnnouncements', function(data) { $('#announcements').html(data); }); }, 120000);` → requests a **404** page every 2 minutes.
2. `connection.on("ReceiveAnnouncement", …)`, `connection.on("ReceiveEventUpdate", …)`, `connection.on("ReceiveResult", …)` (DOM-injecting into `.update-stream`)
3. `connection.on("ReceiveResult", function () { $.get('/Home/GetLeaderboard', function(data) { $('.list-group').html(data); }); });` → 404 + `$('.list-group')` would overwrite every list-group (leaderboard **and** Quick Links) if it ever ran.

**Observed on the served page:** `HubConnectionBuilder` count = **0** in HTML, `dashboard.js` included = 1, `connection.` references = **4**, `/Home/Get` references = **3**, `setInterval` = 1. Because `connection` is now a `const` inside the IIFE in `dashboard.js`, the inline `connection.on(...)` calls throw **`ReferenceError: connection is not defined`** at page load (3 error events in the console) and never register.

**Impact:** console errors on the public dashboard; a wasted 404 request every 2 minutes; the dead `$('.list-group').html()` handler remains as a landmine. (The good news is the new `dashboard.js` works, so live updates are no longer corrupting the page.)
**Fix:** delete the three legacy inline script blocks from the dashboard view; keep only `dashboard.js`. Also consider making unknown `/Home/Get*` calls fail silently or remove the old references.

---

### N4 — Routes moved; old routes 404 (Medium / Info)

**New (probed anonymously; all 302 → `/Account/Login?ReturnUrl=…`):**
`/Admin`, `/Admin/Dashboard`, `/Admin/Tournaments` (+ `/Create`, `/Edit/{id}`, `/Details/{id}`), `/Admin/Events` (+ `/Create`, `/Details/{id}`, `/Edit/{id}`), `/Admin/Houses` (+ `/Create`, `/Details/{id}`, `/Edit/{id}`), `/Admin/Participants` (+ `/Create`, `/Edit/{id}`), `/Admin/Results` (+ `/Create`, `/Edit/{id}`), `/Admin/Announcements` (+ `/Create`, `/Edit/{id}`), `/Admin/EventTemplates` (+ `/Create`, `/Import`), `/Admin/Users` (+ `/Create`, `/Edit`), `/HouseLeader` (+ `/Dashboard`, `/Dashboard/NotAllowed`, `/Dashboard/Register`, `/Participants`, `/Events`, `/Participants/Edit/{id}`, `/Events/Details/{id}`).

**Now 404 (were 302 → login in round 1):** `/Tournament`, `/Tournament/Create`, `/Event/Create`, `/House/Create`, `/Participant`, `/Result/Create`, `/Announcement/Create`, `/EventTemplate`, `/ClassGroup`, `/ClassGroup/Index`, `/Developer`, `/Developer/Index`, `/Account/Manage`, `/Account/Register`, `/Account/ForgotPassword`, `/HouseLeader/Register`.

**Two things to verify with an Admin login:**
1. Where are the **Class Groups** admin pages? (`/Admin/ClassGroups` is 404; no route matched `class`, `Classes`, `ClassGroup`, `ClassGroups`.)
2. Where is the **Developer** page? (`/Developer`, `/Developer/Index`, `/Admin/Developer`, `/Admin/DevTools`, `/Admin/TestData` all 404 — maybe intentionally absent in non-Development, which is what the checklist expects for non-Dev env; but then the "Development only" checks can only be run in a Development environment.)
Also confirm that the `HouseLeader` **Register** flow is genuinely at `/HouseLeader/Dashboard/Register` (that path is reached from the NotAllowed page? It has links only to `/HouseLeader`, `/HouseLeader/Events`, `/HouseLeader/Participants`, `/`), i.e. discoverability of the registration page from the NotAllowed page.

---

### N5 — Public House Details shows leader's email (Low)

`GET /House/Details/1` → "House Leaders" card now renders `<span>silverpresident@gmail.com</span>` (was the GUID). Showing a personal email address on an anonymous page is a privacy concern and looks like a placeholder; prefer a display name ("House Leader"), or mask the email.

---

### B8 — Demo DB still empty (Info)

Test 25 still has 6 houses and **0** events / participants / results / records / announcements. That prevents verification of: events list with rows, event details + prev/next, result/record lists, event filters, announcements, leaderboard contents, registrations, and most Admin/Leader CRUD checks. With an Admin login, the Developer page (if present in this deployment) or manual entry would generate the data.

---

## 4. Blocked / not verified (needs Administrator login)

Still not verifiable: **all Admin-area items** (dashboard counts/refresh cache, tournament CRUD + activate + publish standings + AgeDate defect, houses CRUD + leader assign/remove, participant CRUD + filters, events CRUD + status, event details add/remove participants, result entry/finalize, results CRUD, announcements CRUD/preview, event templates CRUD/import, class groups, Developer page), **all data-dependent public items**, and the remaining House Leader items (dashboard contents, participant CRUD, age calc, event registration, cross-house denial, unregister) — the House Leader portal is currently unreachable due to N1.

The only admin-adjacent things verified are the negative ones: non-admin is denied `/Admin/*`; anonymous is redirected from every protected route; admin routes exist at `/Admin/*`.

---

## 5. Suggested fix order

1. **N1** — break the `/HouseLeader` ↔ `/HouseLeader/Dashboard/Select` redirect loop (also stops the 502s).
2. **N2** — check App Service logs for the 502s / recycles; persist Data Protection keys.
3. **N3** — close open self-registration (or at least hide the confirmation link and email-sender text in non-Dev), and consolidate the two auth UIs.
4. **N6** — remove the 3 legacy inline dashboard scripts.
5. **N5** — don't publish leader email; use a name.
6. **B8** — seed demo data or provide an Admin login so the remaining ~43 items can be tested.
7. Provide an Admin account + confirm which environment (Development vs Production) this is, so the Developer-page and Admin-area checks can be completed.

---

## 6. Round-2 item-by-item status (delta from round 1)

Only items that changed or were exercised this round are listed; the rest remain 🔒 as in round 1.

| Checklist item | Round 1 | Round 2 |
|---|---|---|
| S1 "A signed-in eligible user can register as a house leader by selecting a house" | 🔒 | ✅ registration works (`/HouseLeader/Dashboard/Register`, house dropdown, POST accepted for house 2) |
| S2 "A user already registered as a leader is not registered twice" | 🔒 | ✅ (`GET .../Register` → 302 `/HouseLeader` after registration) |
| S3 "A user can select the house they are permitted to manage" | 🔒 | ❌ **N1** — selecting/landing on `/HouseLeader/Dashboard/Select` loops back to `/HouseLeader` |
| S4 "A user without a house-leader assignment sees the not-allowed/registration path" | 🔒 | ✅ `/HouseLeader/Dashboard/NotAllowed` (friendly message, links) — but the page does not link to `/HouseLeader/Dashboard/Register`, so registration is not discoverable |
| S5 House Leader dashboard contents | 🔒 | ❌ blocked by N1 (502/loop) |
| S6 "handles absence of active tournament" | 🔒 | 🔒 |
| S7 "leader can unregister…" | 🔒 | 🔒 (portal unreachable) |
| Admin: "Administrator and House Leader navigation is shown only to users with appropriate role/access" | 🔒 | ✅ for non-admin signed-in user (nav shows House Leader Portal + Profile; no Admin link; `/Admin/*` → `/Account/AccessDenied`) |
| Public: "sign-in … redirect to requested public page" | ⚠️ | ✅ `POST /Account/Login?returnUrl=/House` → lands on `/House` |
| Public: "missing public item returns safe not-found page" | ❌ | ✅ 404 page |
| Public: "dashboard live components" | ❌ | ⚠️ `dashboard.js` is correct, but legacy inline scripts still throw / 404 (N6); end-to-end needs admin data |
| Cross-area: "state-changing form rejects missing antiforgery token" | ⚠️ | ✅ 400 page on `/Account/Login`; House Leader Register form has token; all others 🔒 |
| Cross-area: "no unhandled exception page" | ⚠️ | ⚠️ 404/400 pages friendly; but **502 outages** (N1/N2) and `connection is not defined` JS errors (N6) |
| Non-Dev: Developer page unavailable | ✅ | ✅ `/Developer` → 404 (and no nav link) — but confirm intended location with Admin login |
| Security headers | ❌ | ✅ |
| Login page legal links | ❌ | ✅ |
| House leader display (public) | ❌ GUID | ⚠️ email shown (N5) |

**Round-2 totals:** 74 checklist items → 12 ✅ works · 11 ⚠️ partial · 8 ❌ fails · 43 🔒 blocked on Admin login / N1.

---

**Artefacts:** `…\SportsDayManager\verify\` — `lib.ps1` (HTTP harness), `retest*.ps1` (round-2 probes), `out\` (saved HTML/JS: `home-v2.html`, `404-v2.html`, `dashboard-v2.js`, `hl-register.html`, `hl-notallowed.html`, `hl-select.html`, …), `cookies-*.json` (sessions).
**Note:** the QA user `qa.goose.20261224144241@example.com` and the `HouseLeader` row for Bell house (id 2) were created by this test.
