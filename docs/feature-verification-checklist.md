# Feature Verification Checklist

Use this checklist against a database containing at least one active tournament,
houses, participants, events, scored results, records, announcements, and event
updates. Include an unscored event and enough data to exercise each division,
class group, filter, and standing. Test with separate Administrator, House
Leader, and anonymous-browser sessions. Record the environment, account, date,
and outcome beside each item.

## House Leader area

Access requires an authenticated user. Verify a leader can act only for their
selected house, while an administrator can select any house.

### Access and dashboard

- [ ] A signed-in eligible user can register as a house leader by selecting a house.
- [ ] A user already registered as a leader is not registered twice.
- [ ] A user can select the house they are permitted to manage; an administrator can select any house.
- [ ] Selecting a house completes without a redirect loop, and the selected house remains available on the next request.
- [ ] A user without a house-leader assignment sees the not-allowed/registration path.
- [ ] The dashboard shows the selected house, active tournament, participant list, participant total, points, event total, and events with registrations.
- [ ] The dashboard handles the absence of an active tournament with a clear message.
- [ ] A leader can unregister, and the portal subsequently denies management access until a valid house is selected again.

### Participant management

- [ ] The participant list contains only the selected house's participants in the active tournament and is correctly ordered.
- [ ] A leader can add a participant with all required details and the participant is assigned to the selected house and active tournament.
- [ ] Age is calculated from the tournament age date when a participant is added.
- [ ] A leader can edit their participant and the recalculated age and updated values are shown afterward.
- [ ] A leader can open the delete confirmation and delete their participant.
- [ ] Invalid/missing form values remain on the form with validation feedback and do not create or alter a participant.
- [ ] Requests for another house's participant cannot view, edit, or delete it.

### Event registrations

- [ ] The event list shows active-tournament events, each event's house registration count, total registration count, and the house's registered participants.
- [ ] Event details show the selected event and the selected house's registrations.
- [ ] The registration screen separates eligible available participants from participants already registered.
- [ ] A leader can register an eligible participant and the registration count/list updates.
- [ ] The application prevents a duplicate registration for the same participant and event.
- [ ] The application prevents registration of a participant from another house.
- [ ] The per-house participant limit is enforced when the event has one.
- [ ] A leader can unregister one of their house's participants from an event; another house's registration cannot be removed.
- [ ] Eligibility respects division and class group. Verify edge cases for open division/open class and for each configured class group.

## Admin area

Access requires an Administrator account. Confirm each changing operation shows a
success/error message, persists after refresh, and rejects invalid data.

### Dashboard and tournaments

- [ ] The dashboard shows counts for tournaments, events, participants, results, announcements, and houses, plus the active tournament and recent activity.
- [ ] Refresh cache updates dashboard data without an error.
- [ ] An administrator can list, create, view, edit, and delete tournaments.
- [ ] Activating a tournament makes it the active tournament for the House Leader and public areas; switching active tournaments updates those views.
- [ ] Publishing points standings creates the standings announcement, refreshes tournament summaries, and makes it visible publicly.
- [ ] Publishing with no placed results shows the expected no-results message and does not create a misleading announcement.
- [ ] Tournament age date survives both create and edit, then supports correct participant age calculations.

### Houses, leaders, and participants

- [ ] An administrator can list, create, view, edit, and delete houses.
- [ ] House details and house-event views show the expected related data.
- [ ] An administrator can add a user as a house leader and remove a house-leader assignment.
- [ ] The participant list filters by tournament and house.
- [ ] An administrator can create, view, edit, and delete participants; changes appear in the selected tournament/house data.

### Event setup and templates

- [ ] An administrator can list events and filter them by status.
- [ ] An administrator can create, view details of, edit, delete, and update the status of an event.
- [ ] Event details allow adding and removing participants, and reject inappropriate/duplicate additions.
- [ ] Result entry displays the event's participants and saves result values, placements, points, and record indicators as applicable.
- [ ] Result-entry actions (for example save/finalize where provided) lead to the expected event status and public update.
- [ ] The template list filters by class, gender, and category.
- [ ] An administrator can create, view, edit, delete, activate/deactivate, and import event templates.
- [ ] Importing selected templates and importing all active templates creates the expected events in the active tournament without unexpected duplicates.
- [ ] Class groups can be listed and edited; changed maximum ages/descriptions are reflected in subsequent classification/eligibility checks.

### Results and announcements

- [ ] An administrator can list, create, edit, and delete results; totals, placements, points, and record state are retained.
- [ ] Result changes update the relevant event, house, dashboard, and public result data.
- [ ] An administrator can list, create, edit, enable/disable, and delete announcements.
- [ ] Announcement preview renders the authored Markdown safely and the published view shows enabled announcements only.
- [ ] Creating, changing status, or deleting an announcement updates the public dashboard/announcement view without a full manual refresh where SignalR is available.

### Development-only tools

- [ ] In Development only, the Developer page is available and reports its data counts.
- [ ] Generate events, participants, participation, and results produce the stated test data.
- [ ] Each cleanup action removes only its named test-data scope and refreshes counts.
- [ ] In non-Development environments, the Developer navigation/page is unavailable.

## Public view

Run these checks in an anonymous browser as well as on a small viewport. Public
pages must remain usable without authentication.

### Dashboard and live updates

- [ ] The dashboard loads current tournament summary data: overall/division leaderboards, counts, announcements, and update stream.
- [ ] The dashboard gracefully handles no active tournament or no data.
- [ ] Announcement, result/score, and event-status changes made in Admin are reflected by the appropriate live/dashboard components.
- [ ] The announcements and update-stream refresh endpoints return current content and recover from a temporary SignalR disconnection/reconnection.
- [ ] The dashboard renders only the current `dashboard.js` wiring: it has no legacy inline SignalR handlers, `/Home/Get*` requests, or browser `connection is not defined` errors.

### Events, houses, results, and records

- [ ] Events list shows active-tournament events with their schedule/status and links to details.
- [ ] Event details show event data/results and previous/next event navigation works at both ends of the sequence.
- [ ] Houses list shows every house; house details show active-tournament standings/results and link to its participants and results.
- [ ] Public house leader names use the attached user's approved display name; user IDs, usernames, and email addresses are never displayed.
- [ ] With no scored results, overall and division standings show no ranking rather than every house as first; scored ties use the intended shared-rank presentation.
- [ ] House participant and results pages show the selected house only, use the active tournament, agree with the dashboard athlete count, and link back to the correct house/event details.
- [ ] Results list supports every supplied filter and reset, reports summary statistics, and links to result details.
- [ ] Result detail links correctly to its house and event.
- [ ] Records list supports filters and reset, reports existing/new/total counts, and links to the event record details.
- [ ] Announcement list displays enabled announcements in the expected priority/order; announcement details open the selected item.
- [ ] Updates page displays recent updates and refreshes its feed.

### Public accessibility and account paths

- [ ] All public navigation links work for an anonymous user: Dashboard, Houses, Events, Results, Records, Announcements, Updates, and Privacy.
- [ ] A missing public item returns a safe not-found/error page without internal details.
- [ ] Sign-in, sign-out, access-denied, and password-change paths redirect to the requested public page after completion where applicable.
- [ ] Administrator and House Leader navigation is shown only to users with the appropriate authenticated role/access.
- [ ] The branded `/Account/*` pages are the only public authentication surface; default `/Identity/Account/*` UI routes, including self-registration, are unavailable.
- [ ] Public, login, and branded error responses include HSTS, `nosniff`, frame, referrer, permissions-policy, and Content-Security-Policy headers.

## Cross-area regression checks

- [ ] Every state-changing form rejects a missing or invalid anti-forgery token.
- [ ] Forms and links remain usable on mobile-sized screens.
- [ ] A result entered in Admin is visible in the House Leader and public views with consistent placement, points, and record status.
- [ ] An event registration made by a House Leader is visible to Admin result entry and public event/house information where that data is displayed.
- [ ] Authentication and authorization prevent anonymous or incorrectly privileged users from performing House Leader/Admin actions.
- [ ] Errors are user-friendly, no unhandled exception page is shown, and the server log contains the relevant error entry.
- [ ] A warm `/Result` request completes within the agreed response-time target and produces no 5xx response; record cold-start behavior separately.
- [ ] An authenticated session remains valid through an application restart or deployment swap, and monitoring shows no unexplained 502 burst.
