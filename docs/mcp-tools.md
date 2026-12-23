# SportsDay MCP server

The application exposes an authenticated Model Context Protocol (MCP) endpoint at `/mcp`. It is registered in `SportsDay.Web/Program.cs` and uses the HTTP transport supplied by `ModelContextProtocol.AspNetCore`.

## Access

`/mcp` requires the `McpAccess` authorization policy. A caller must authenticate with either an Identity session or a bearer token that has the `mcp` scope and one of these roles: `Administrator`, `Judge`, `Scorekeeper`, or `HouseLeader`.

Bearer tokens can be obtained through either implemented OAuth flow:

- Authorization Code with PKCE (`S256`): an authenticated user visits `GET /connect/authorize`; the five-minute, single-use code is exchanged at `POST /connect/token`.
- Client credentials: a configured service client posts `grant_type=client_credentials`, its configured client ID, and its distinct client secret to `POST /connect/token`. The token represents the fixed Identity user configured by `OAuth:ClientCredentials:UserId`.

Password grant is not implemented. `GET /connect/userinfo` accepts a validated bearer token. See [authentication and authorization](authentication-and-authorization.md) for request requirements and configuration.

## Tool catalogue

The names below are the MCP names exposed by the server, rather than C# method names.

| Domain | Tools |
| --- | --- |
| Tournaments | `get_active_tournament`, `list_tournaments`, `get_tournament_by_id`, `create_tournament`, `update_tournament`, `set_active_tournament` |
| Events | `list_active_tournament_events`, `get_event_by_id`, `create_event`, `update_event`, `get_eligible_participants_for_event`, `add_participant_to_event`, `remove_participant_from_event` |
| Participants | `list_all_participants`, `get_participants_by_house`, `get_participant_by_id`, `create_participant`, `update_participant`, `delete_participant` |
| Results | `list_all_results`, `get_results_by_event`, `get_results_by_house`, `get_top_results`, `get_result_statistics`, `update_result` |
| Houses | `list_houses`, `get_house_rankings`, `get_house_details`, `update_house`, `list_house_leaders`, `assign_house_leader` |
| Records | `list_records`, `list_new_records`, `get_record_by_event` |
| Event templates | `list_event_templates`, `create_event_template`, `update_event_template`, `import_templates_to_tournament` |
| Dashboards | `get_admin_dashboard_summary`, `get_public_dashboard_summary` |

## Tool authorization

- Administrator-only: tournament creation, updates, and activation; event and template creation/updates; template imports; house updates; result updates; and house-leader listing/assignment.
- House-owned mutations: participant creation, updates, deletion, and event registration/removal require an administrator or a HouseLeader assignment for the participant's house. Participant updates recalculate age and class group from the date of birth and tournament age date.
- The other catalogue entries are authenticated reads. In particular, participant and result reads are not house-scoped by the current implementation.

MCP tools call the same service layer as the MVC application. They do not currently provide tools for every MVC capability: announcements, result entry/editing, event status/publishing, house CRUD, class-group maintenance, and developer-only actions are absent. This is an implementation gap, not an alternative API surface.
