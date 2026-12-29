# Feature Verification Checklist

Use this checklist for a release candidate or a meaningful feature change. It
covers the MVC application, public experience, real-time updates, and the
authenticated MCP server. The canonical MCP tool inventory is maintained in
[MCP tools](mcp-tools.md).

## Test setup and evidence

- [ ] Record the application version/commit, environment, database name, test date, tester, browser/client version, and any relevant configuration differences.
- [ ] Use an isolated, recoverable test database. Seed an active tournament, an inactive tournament, houses, participants across divisions and class groups, scheduled and unscored events, scored events/results, records, announcements, event updates, and house messages.
- [ ] Prepare separate anonymous, Administrator, House Leader (assigned to one house), authenticated non-privileged, and MCP service/client sessions. Do not reuse cookies or bearer tokens between role checks.
- [ ] Include boundary data: open division/class group, every configured class group, participant-limit boundary, duplicate registration/result attempts, cancelled/completed events, missing IDs, and invalid form/tool inputs.
- [ ] For each item, record pass/fail, actual result, relevant ID/URL/tool input, timestamp, and supporting evidence (screenshot, response, log correlation ID, or test output).
- [ ] Restore or delete all temporary data after verification. Record deliberately retained data and the reason it was retained.

## House Leader area

Access requires an authenticated user. Verify that a leader can act only for
their selected house, while an administrator can select any house.

### Access and dashboard

- [ ] A signed-in eligible user can register as a house leader by selecting a house.
- [ ] A user already registered as a leader is not registered twice.
- [ ] A user can select only a permitted house; an administrator can select any house.
- [ ] Selecting a house completes without a redirect loop and remains selected on the next request.
- [ ] A user without a house-leader assignment sees the not-allowed/registration path.
- [ ] The dashboard shows the selected house, active tournament, participant list/count, points, event count, and events with registrations.
- [ ] The dashboard clearly handles no selected house and no active tournament.
- [ ] A leader can unregister; management access is denied until a valid house is selected again.

### Participant management

- [ ] The participant list contains only the selected house's participants in the active tournament and is correctly ordered.
- [ ] A leader can add a participant with all required details; it is assigned to the selected house and active tournament.
- [ ] Age and class group are calculated from the tournament age date, not from submitted derived values.
- [ ] A leader can edit an owned participant and sees recalculated age/classification and saved values afterward.
- [ ] A leader can open the delete confirmation and delete an owned participant.
- [ ] Invalid or missing form values remain on the form with validation feedback and do not create or alter a participant.
- [ ] Requests for another house's participant cannot view, edit, or delete it, including direct URL tampering.

### Event registrations and messages

- [ ] The event list shows active-tournament events, each event's house registration count, total registration count, and the house's registered participants.
- [ ] Event details show the selected event and the selected house's registrations.
- [ ] The registration screen separates eligible available participants from participants already registered.
- [ ] A leader can register an eligible owned participant and the count/list updates.
- [ ] Duplicate registration, a participant from another house, and an over-limit registration are rejected without data changes.
- [ ] Eligibility respects division and class group, including open division/open class and every configured class group.
- [ ] A leader can unregister an owned participant; another house's registration cannot be removed.
- [ ] A leader sees only messages for the selected house, can open a message, and can acknowledge it; unread counts/previews update correctly.

## Admin area

Access requires an Administrator account. Confirm each changing operation gives
a user-friendly result, persists after refresh, rejects invalid data, and is
unavailable to non-administrators.

### Dashboard and tournaments

- [ ] The dashboard shows counts for tournaments, events, participants, results, announcements, and houses, plus the active tournament and recent activity.
- [ ] Refreshing cached dashboard data completes without error.
- [ ] An administrator can list, create, view, edit, and delete tournaments.
- [ ] Activating a tournament changes the active tournament in House Leader and public areas; switching it updates those views.
- [ ] Publishing points standings creates the intended standings announcement, refreshes tournament summaries, and exposes it publicly.
- [ ] Publishing with no placed results shows the expected no-results message and does not create a misleading announcement.
- [ ] Tournament date and age date survive create/edit; changing the age date eventually recalculates affected participant age/classification.

### Houses, users, leaders, and participants

- [ ] An administrator can list, create, view, edit, and delete houses; details and house-event views show expected related data.
- [ ] An administrator can create, edit, enable/disable, and view user accounts and roles; the current administrator and sole enabled administrator cannot be disabled.
- [ ] An administrator can add, update, and remove house-leader assignments.
- [ ] The participant list filters correctly by tournament and house.
- [ ] An administrator can create, view, edit, move where supported, and delete participants; changes appear in the selected tournament/house data.

### Event setup, templates, and scoring

- [ ] An administrator can list events and filter by status.
- [ ] An administrator can create, view, edit, delete, publish/unpublish where provided, and update event status.
- [ ] Event details allow adding/removing participants and reject inappropriate or duplicate additions.
- [ ] Result entry displays event participants and saves values, placements, points, and record indicators as applicable.
- [ ] Result actions (for example save/finalize/publish where provided) produce the expected event status and public update.
- [ ] The template list filters by class group, gender group, and category.
- [ ] An administrator can create, view, edit, delete, activate/deactivate, and import event templates.
- [ ] Importing selected templates and all active templates creates the expected active-tournament events without unexpected duplicates.
- [ ] Class groups can be listed and edited; changed maximum ages/descriptions affect subsequent classification and eligibility checks.

### Content, messages, and background updates

- [ ] An administrator can list, create, edit, and delete results; totals, placements, points, and record state are retained.
- [ ] Result changes update the relevant event, house, dashboard, and public result data.
- [ ] An administrator can list, create, edit, enable/disable, and delete announcements.
- [ ] Announcement preview renders authored Markdown safely; public views show enabled announcements only in intended priority/order.
- [ ] An administrator can create, edit, and delete event updates; public updates show the correct event, author, time, and message.
- [ ] An administrator can create, edit, and delete house messages and house leaders receive the correct scoped notification/message state.
- [ ] Triggered point-standing updates complete asynchronously, update the expected scope, and do not block the admin request.
- [ ] Announcement, result, event-status, and event-update changes refresh relevant public components without a full manual reload where SignalR is available.

### Development-only tools

- [ ] In Development only, the Developer page is available and reports its data counts.
- [ ] Generate events, participants, participation, and results produce the stated test data.
- [ ] Each cleanup action removes only its named test-data scope and refreshes counts.
- [ ] In non-Development environments, Developer navigation and pages are unavailable.

## Public view

Run these checks anonymously and on a small viewport. Public pages must remain
usable without authentication.

### Dashboard and live updates

- [ ] The dashboard loads current tournament summary data: overall/division leaderboards, counts, announcements, and update stream.
- [ ] The dashboard gracefully handles no active tournament and no data.
- [ ] Announcement, result/score, and event-status changes made in Admin update the appropriate live/dashboard components.
- [ ] Announcement and update-stream refresh endpoints return current content and recover after a temporary SignalR disconnect/reconnect.
- [ ] The dashboard renders only current `dashboard.js` wiring: no legacy inline SignalR handlers, `/Home/Get*` requests, or browser `connection is not defined` errors.

### Events, houses, results, and records

- [ ] Events list shows active-tournament events with schedule/status and links to details.
- [ ] Event details show event data/results; previous/next navigation works at both ends of the sequence.
- [ ] Houses list shows every house; house details show active-tournament standings and link to participants, participation, and results.
- [ ] Public house-leader names use approved display names only; user IDs, usernames, and email addresses are never displayed.
- [ ] With no scored results, overall/division standings show no ranking rather than every house as first; scored ties use the intended shared-rank presentation.
- [ ] House participant, participation, and result pages show only the selected house, use the active tournament, agree with dashboard athlete counts, and link to correct house/event details.
- [ ] Results and records lists support every supplied filter and reset, report accurate summary counts, and link to details.
- [ ] Result detail links correctly to its house and event; record details link to the correct event.
- [ ] Announcement list displays enabled announcements in expected priority/order; details open the selected item.
- [ ] Updates page displays recent updates and refreshes its feed.

### Accessibility, responsive behavior, and account paths

- [ ] Keyboard-only navigation reaches navigation, filters, forms, dialogs/confirmations, and error messages in a sensible order with a visible focus indicator.
- [ ] Forms provide associated labels, validation errors are announced/readable, and colour is not the sole indicator of status or error.
- [ ] Text, controls, tables, and navigation remain usable at a small viewport and 200% browser zoom without unintended horizontal page scrolling.
- [ ] All public navigation links work anonymously: Dashboard, Houses, Events, Results, Records, Announcements, Updates, and Privacy.
- [ ] A missing public item returns a safe not-found/error page without internal details.
- [ ] Sign-in, sign-out, access-denied, profile, and password-change paths return to the requested public page where applicable.
- [ ] Administrator and House Leader navigation is visible only to appropriately authorized users.
- [ ] Branded `/Account/*` pages are the only public authentication surface; default `/Identity/Account/*` UI routes, including self-registration, are unavailable.
- [ ] Public, login, and branded error responses include the required security headers: HSTS (under HTTPS), `nosniff`, frame, referrer, permissions-policy, and Content-Security-Policy.

## MCP tools

Use an MCP client against `/mcp` with the same isolated data. Test the current
catalogue in [MCP tools](mcp-tools.md), not only the tools exercised by the web
UI. Pace calls to respect configured rate limits; retry a suspected rate-limit
response after the documented/backoff interval and record it separately from a
functional failure.

### Discovery, transport, and OAuth

- [ ] Anonymous `GET` and `POST` requests to `/mcp` receive an OAuth `401` challenge, never an HTML login redirect or an unhandled error.
- [ ] `/.well-known/oauth-protected-resource` identifies the MCP endpoint and authorization server; `/.well-known/oauth-authorization-server` advertises supported authorization, token, PKCE, and registration endpoints.
- [ ] An authorized client can initialize the Streamable HTTP transport, list tools, list resources, and read `sportsday://documentation/mcp-tools`.
- [ ] The documentation resource matches the deployed tool names and behavior; every listed tool is discoverable and no unexpected write tool is exposed.
- [ ] A public client can register with PKCE, complete explicit Allow/Deny consent, exchange a single-use authorization code, and use the resulting access token.
- [ ] Invalid/expired/redeemed authorization codes, invalid PKCE verifier, invalid redirect URI, and denied consent are rejected without issuing tokens.
- [ ] Refresh-token rotation works; the replacement token works and the redeemed refresh token is rejected.
- [ ] Client-credentials flow works only for configured clients; password grant and tokens lacking the `mcp` scope are rejected.
- [ ] Token expiry, revocation/security-stamp change, malformed bearer tokens, and wrong audience/issuer fail safely with no tool execution.

### MCP authorization and tenancy

- [ ] `whoami` identifies the authenticated user and role context without exposing secrets or token contents; `get_server_info` returns safe operational metadata only.
- [ ] Administrator-only tools reject House Leader, Viewer/non-privileged, and anonymous callers before making a data change.
- [ ] A House Leader can mutate only participants and registrations belonging to their assigned house; direct-ID mutation attempts against another house are denied. Verify all authenticated read scopes match the documented tool contract.
- [ ] An Administrator can perform authorized cross-house operations.
- [ ] Unauthorized, unknown-ID, invalid-enum, malformed-ID, missing-required-argument, and duplicate requests return a clear, non-sensitive MCP error and do not change data.
- [ ] MCP responses use flat, serializable protocol models where required and contain no circular-reference failures, Identity secrets, access tokens, or unapproved personal data.

### MCP read and navigation coverage

- [ ] Exercise each read-only catalogue tool at least once with valid data and confirm its fields, filtering, ordering, pagination/size behavior where applicable, and empty-result behavior.
- [ ] Verify tournament, event, participant, house, result, record, template, announcement, event-update, house-message, class-group, user/role, standings, and dashboard reads agree with the MVC/public views for the same data.
- [ ] Verify event navigation returns the correct previous/next event at normal and boundary positions.
- [ ] Verify registration and eligibility reads distinguish eligible, already registered, ineligible, and limit-reached participants.
- [ ] Verify read results do not imply unloaded related collections are empty; use the corresponding dedicated lookup tools to validate related data.

### MCP mutation workflows

- [ ] In a the active tournament/data set, exercise every create, update, status/publication, import/clone, scoring, registration, assignment, role, standings, and delete tool exposed in the catalogue.
- [ ] Test data can be left in place as this entire system is a demo system.
- [ ] For each lifecycle, verify create → read → update → read → delete/rollback where the operation is supported; confirm the final state in both MCP and MVC/public views.
- [ ] Verify participant creation/update derives age and class group from date of birth and tournament age date; verify explicit house/tournament moves enforce authorization and preserve intended registrations/results behavior.
- [ ] Verify registration tools reject duplicates, cross-house access, ineligible divisions/class groups, and participant-limit violations; an unsuccessful removal must not report success.
- [ ] Verify scoring/result tools recalculate placements, points, record flags, house rankings, and public result data; invalid placements/measurements and duplicate results are rejected.
- [ ] Verify tournament activation, clone/import operations, event status/publication, announcements, event updates, house messages, class groups, templates, and user/role changes have the same validation and observable effects as MVC operations.
- [ ] Verify queued and synchronous standing-refresh tools affect only their requested tournament/division/house/event/participant scope and eventually report consistent standings.
- [ ] Verify destructive or non-reversible operations only run on disposable data; record any intentionally unavailable delete/rollback capability as a test limitation.

### MCP real-time, resilience, and audit checks

- [ ] Confirm MCP mutations that change scores/results, event status, announcements, or updates trigger the expected SignalR/public refresh behavior.
- [ ] Retry each mutation after a transient transport failure and verify no unintended duplicate entity, registration, result, or message is created.
- [ ] Burst and sustained calls receive predictable rate-limit responses; the client can back off and recover without data loss or misleading success messages.
- [ ] Confirm service/application logs capture server-side tool exceptions with a correlation identifier while MCP callers receive no internal stack trace or sensitive detail.
- [ ] Re-run key read tools after app restart/deployment swap and token refresh to confirm transport recovery, authorization continuity, and no unexplained 5xx/502 responses.

## Cross-area regression checks

- [ ] Every state-changing MVC form rejects a missing or invalid anti-forgery token.
- [ ] Authentication and authorization prevent anonymous or incorrectly privileged users from performing House Leader/Admin actions.
- [ ] A result entered through Admin is visible in House Leader, public, and MCP views with consistent placement, points, and record status.
- [ ] An event registration made by a House Leader is visible in Admin result entry, MCP registration reads, and relevant public event/house information.
- [ ] A change made through MCP is visible in the corresponding MVC/public view; a change made through MVC is visible through MCP reads.
- [ ] Errors are user-friendly, no unhandled exception page or stack trace is shown, and server logs contain the relevant error entry.
- [ ] A warm `/Result` request completes within the agreed response-time target with no 5xx response; record cold-start behavior separately.
- [ ] An authenticated session remains valid through an application restart or deployment swap, and monitoring shows no unexplained 502 burst.
- [ ] Run the automated test suite and record its result; investigate any new test failure before release.
