# SportsDay MCP server

The application exposes an authenticated Model Context Protocol (MCP) endpoint at `/mcp`. It is registered in `SportsDay.Web/Program.cs` and uses the HTTP transport supplied by `ModelContextProtocol.AspNetCore`.

## Client documentation resource

After authenticating to `/mcp`, clients can discover this exact, versioned tool catalogue through MCP `resources/list` and read it with `resources/read` at `sportsday://documentation/mcp-tools` (`text/markdown`). The document is embedded in the web application at build time, so the resource always corresponds to the deployed application version rather than relying on a source-tree file being present.

## Access

`/mcp` requires the `McpAccess` authorization policy. A caller must authenticate with either an Identity session or a bearer token that has the `mcp` scope and one of these roles: `Administrator`, `Judge`, `Scorekeeper`, or `HouseLeader`.

Unauthenticated requests receive a `401 Unauthorized` OAuth challenge that points to `/.well-known/oauth-protected-resource`; clients can then discover the authorization and token endpoints through `/.well-known/oauth-authorization-server`.

Bearer tokens can be obtained through either implemented OAuth flow:

- Authorization Code with PKCE (`S256`): an authenticated user visits `GET /connect/authorize`, reviews the explicit Allow/Deny consent screen, then exchanges the five-minute, single-use code at `POST /connect/token`.
- Client credentials: a configured service client posts `grant_type=client_credentials`, its configured client ID, and its distinct client secret to `POST /connect/token`. The token represents the fixed Identity user configured by `OAuth:ClientCredentials:UserId`.

Clients such as Postman can register a public PKCE client with RFC 7591 `POST /connect/register`. The registration metadata advertises this endpoint, and a supplied `client_name` is displayed on the consent screen instead of the generated client ID. Postman's default `authorization_code` and `refresh_token` selection is supported; refresh tokens are rotated at `POST /connect/token`.

Password grant is not implemented. `GET /connect/userinfo` accepts a validated bearer token. See [authentication and authorization](authentication-and-authorization.md) for request requirements and configuration.

## Tool catalogue

The names below are the MCP names exposed by the server, rather than C# method names.

| Domain | Tools |
| --- | --- |
| Tournaments | `get_active_tournament`, `list_tournaments`, `get_tournament_by_id`, `create_tournament`, `update_tournament`, `set_active_tournament`, `clone_tournament` |
| Events | `list_active_tournament_events`, `list_all_events`, `get_event_by_id`, `get_next_event`, `get_previous_event`, `create_event`, `update_event`, `update_event_status`, `set_event_publication`, `update_event_record`, `delete_event`, `delete_tournament_events`, `get_eligible_participants_for_event`, `list_event_registrations`, `list_participant_registrations`, `add_participant_to_event`, `remove_participant_from_event` |
| Participants | `list_all_participants`, `get_participants_by_house`, `get_participant_by_id`, `create_participant`, `update_participant`, `change_participant_house`, `change_participant_tournament`, `delete_participant` |
| Results | `list_all_results`, `get_results_by_event`, `get_results_by_house`, `get_result_by_id`, `get_top_results`, `get_result_statistics`, `create_result`, `update_result`, `delete_result`, `score_event`, `publish_event_results` |
| Houses | `list_houses`, `get_house_rankings`, `get_house_details`, `create_house`, `update_house`, `delete_house` |
| House leaders | `list_house_leaders`, `get_house_leader_by_id`, `create_house_leader`, `update_house_leader`, `delete_house_leader` |
| Users and roles | `list_users_with_roles`, `list_roles`, `create_user`, `assign_role`, `remove_role` |
| Announcements | `list_announcements`, `get_announcement_by_id`, `create_announcement`, `update_announcement`, `delete_announcement` |
| House messages | `list_house_messages`, `get_house_message_by_id`, `create_house_message`, `update_house_message`, `mark_house_message_read`, `mark_all_house_messages_read`, `delete_house_message` |
| Event updates | `list_event_updates`, `get_event_update_by_id`, `create_event_update`, `update_event_update`, `delete_event_update` |
| Event class groups | `list_event_class_groups`, `update_event_class_group` |
| Standings | `refresh_tournament_standings`, `queue_active_tournament_point_standings_update`, `queue_house_point_standings_update`, `queue_athlete_point_standings_update`, `queue_event_point_standings_update` |
| Records | `list_records`, `list_new_records`, `get_record_by_event` |
| Event templates | `list_event_templates`, `list_all_event_templates`, `get_event_template_by_id`, `get_event_templates_by_class_group`, `get_event_templates_by_gender_group`, `get_event_templates_by_category`, `create_event_template`, `update_event_template`, `delete_event_template`, `import_templates_to_tournament`, `import_selected_templates_to_tournament` |
| Dashboards | `get_admin_dashboard_summary`, `get_public_dashboard_summary` |
| System | `whoami`, `get_server_info` |

## Prompt catalogue

`create_point_standings_announcement` prepares a Markdown announcement from live active-tournament data. It instructs the MCP client to obtain the active tournament, current event statuses, and house rankings; report both the `Scored` event count and the completed-event count (the combined `Completed` and `Scored` statuses); and list ranked house point totals. The prompt produces a draft for review and only directs the client to call the administrator-only `create_announcement` tool after the user explicitly approves publication. It accepts optional additional instructions for the announcement wording, audience, or publication.

## Tool parameters

- ResultLabel (for create_result and update_result) Null or status 'DQ' for disqualified, 'DNS' for did not start, 'DNF'  for did not finish";


## Tool authorization

- Administrator-only: tournament creation, updates, and activation; all-event and all-template reads; event and template creation, updates, deletion, status changes, and imports; house and house-leader management; user/role inspection; announcement, event-update, class-group, and house-message creation/update/deletion; standings rebuilds and queued standings updates; and result updates.
- House-message reads and `mark_house_message_read` require an administrator or HouseLeader ownership of the message's house.
- House-owned mutations: participant creation, updates, deletion, and event registration/removal require an administrator or a HouseLeader assignment for the participant's house. Participant creation assigns the next `ParticipantNumber` within its tournament; participant updates recalculate age and class group from the date of birth and tournament age date.
- The other catalogue entries are authenticated reads. In particular, participant and result reads are not house-scoped by the current implementation.

MCP tools call the same service layer as the MVC application. Developer-only generation and cleanup actions remain intentionally unavailable outside DEBUG builds.

## Registration and publication semantics

`get_eligible_participants_for_event` is an advisory class/division matching aid. Administrators may intentionally register a participant outside those criteria when operational requirements require it; this is expected behaviour and must not be reported as a defect.

`publish_event_results` publishes only scored or explicitly labelled results (DQ, DNF, or DNS). Unscored registration rows remain unpublished. Publishing or unpublishing results also applies the same publication state to the event, and changes its status to `Scored` or `Completed` respectively.

| Tool | `isPublished: true` | `isPublished: false` |
| --- | --- | --- |
| `publish_event_results` | Publishes scored/labelled results and changes the event to `Scored`. | Unpublishes those results and changes the event to `Completed`. |
| `set_event_publication` | Changes only event visibility. | Changes only event visibility. |

## Response shapes

MCP responses for participant, event-detail, event-update, house-leader, result-update, standings-refresh, and dashboard tools are flat protocol models. Participant responses include the system-assigned tournament-scoped `ParticipantNumber`. They expose related item IDs and display names where applicable, rather than Entity Framework navigation graphs; clients must use the corresponding lookup tools for further detail.
