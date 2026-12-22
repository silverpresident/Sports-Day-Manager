# SportsDay MCP Server & Tools

The **SportsDay MCP Server** exposes the SportsDay tournament management system functions through the Model Context Protocol (MCP) standard.

## Base Endpoint & Authentication

- **MCP Endpoint**: `/mcp`
- **OAuth 2.0 Token Endpoint**: `/connect/token`
- **OAuth 2.0 UserInfo Endpoint**: `/connect/userinfo`
- **Authentication Method**: JWT Bearer token (`Authorization: Bearer <access_token>`) or an authenticated ASP.NET Core Identity session.
- **Interactive HTTP API documentation**: `/swagger`

`/mcp` requires an authenticated user. MCP tools use the request identity and role claims, so write operations are performed on behalf of that user.

---

## Token Acquisition (OAuth 2.0)

To acquire a JWT token to use with the MCP Server, issue a POST request to `/connect/token`:

```http
POST /connect/token
Content-Type: application/x-www-form-urlencoded

grant_type=password&username=admin@sportsday.com&password=YourPassword123!
```

The token endpoint also supports `client_credentials`. Its client secret is the configured `Jwt:Secret`; production deployments must supply that secret through Key Vault or application settings, never source control. JWT validation uses `Jwt:Issuer` and `Jwt:Audience` (defaults are available for local development only). Tokens expire after `Jwt:ExpiryMinutes` (480 minutes by default).

Use the returned `access_token` as a Bearer token when initializing an MCP client connection to `/mcp`.

## Authorization

Read tools require an authenticated connection. Tools that create, activate, import, delete, or assign resources perform role checks in their tool implementation. Administrator-only operations are explicitly marked below. House-leader operations are constrained by the authenticated user's house-leader association.

---

## MCP Tools Directory

Grouped by domain class in `SportsDay.Web/McpTools/`:

### 1. Tournament Tools (`TournamentMcpTools.cs`)
- `get_active_tournament()`: Gets the currently active tournament details.
- `list_tournaments()`: Lists all tournaments in the system.
- `get_tournament_by_id(Guid id)`: Gets tournament details by ID.
- `create_tournament(string name, DateTime tournamentDate, DateTime? ageDate)`: Creates a new tournament (Requires Administrator role).
- `set_active_tournament(Guid id)`: Sets specified tournament as active (Requires Administrator role).

### 2. Event Tools (`EventMcpTools.cs`)
- `list_active_tournament_events()`: Lists all events in the active tournament.
- `get_event_by_id(Guid eventId)`: Gets event details by Event ID, including details and results.
- `create_event(Guid tournamentId, string name, int eventNumber, DivisionType genderGroup, int classGroupNumber, string category, EventType type, DateTime? scheduledTime, decimal? record, string? recordHolder)`: Creates a new event (Requires Administrator role).
- `get_eligible_participants_for_event(Guid eventId)`: Gets all participants eligible to participate in an event.
- `add_participant_to_event(Guid eventId, Guid participantId)`: Registers/assigns a participant to an event on behalf of the authenticated user.
- `remove_participant_from_event(Guid eventId, Guid participantId)`: Removes a participant from an event.

### 3. Participant Tools (`ParticipantMcpTools.cs`)
- `list_all_participants()`: Lists all participants across the system.
- `get_participants_by_house(int houseId)`: Gets all participants belonging to a specific house.
- `get_participant_by_id(Guid participantId)`: Gets participant details by ID.
- `create_participant(Guid tournamentId, int houseId, string firstName, string lastName, DateTime dateOfBirth, DivisionType genderGroup, int classGroupNumber)`: Registers a new participant on behalf of the authenticated user.
- `delete_participant(Guid participantId)`: Deletes a participant by ID.

### 4. Result Tools (`ResultMcpTools.cs`)
- `list_all_results()`: Gets all results for the active tournament.
- `get_results_by_event(Guid eventId)`: Gets results for a specific event by Event ID.
- `get_results_by_house(int houseId)`: Gets results for a specific house by House ID.
- `get_top_results(int count)`: Gets top/podium results for the active tournament.
- `get_result_statistics()`: Gets result statistics summary for active tournament.

### 5. House & House Leader Tools (`HouseMcpTools.cs`)
- `list_houses()`: Lists all houses in the system.
- `get_house_rankings()`: Gets house rankings and point totals for the active tournament.
- `get_house_details(int houseId)`: Gets details for a specific house including events and points.
- `list_house_leaders()`: Lists all house leaders.
- `assign_house_leader(int houseId, string userId)`: Assigns a user as a leader for a house (Requires Administrator role).

### 6. Record Tools (`RecordMcpTools.cs`)
- `list_records()`: Gets existing historical records in the active tournament.
- `list_new_records()`: Gets newly broken records during the active tournament.
- `get_record_by_event(Guid eventId)`: Gets record details for a specific event.

### 7. Event Template Tools (`EventTemplateMcpTools.cs`)
- `list_event_templates()`: Lists all active event templates.
- `create_event_template(string name, int classGroupNumber, DivisionType genderGroup, string category, EventType type)`: Creates a new event template (Requires Administrator role).
- `import_templates_to_tournament(Guid tournamentId)`: Imports active templates into a tournament as events (Requires Administrator role).

### 8. Dashboard Tools (`DashboardMcpTools.cs`)
- `get_admin_dashboard_summary()`: Gets admin dashboard summary including tournament status and key metrics.
- `get_public_dashboard_summary()`: Gets public dashboard overview including current standings and ongoing events.
