# SportsDay.Web Memory

- Owns public MVC controllers, Admin and HouseLeader areas, Identity UI, SignalR hub, MCP tools, and application startup.
- `Program.cs` configures Identity, JWT bearer auth, Google authentication, Swagger, SignalR, MCP, migrations, and seeding.
- MCP tools are grouped by domain in `McpTools/`; `/mcp` requires an authenticated JWT or Identity session and acts as the current user.
- JWT configuration is mandatory at startup; production secrets and OAuth client credentials must come from secure configuration, with no signing-key fallback.
- `/mcp` requires the `McpAccess` policy. MCP mutations enforce administrator or house-ownership authorization through `McpAuthorizationService`.
- New external users are denied unless their email or domain is listed in `Authentication:External`; Google and Microsoft providers are configured independently.
- OAuth interactive clients use `/connect/authorize` plus PKCE (`S256`) and exchange a five-minute single-use code at `/connect/token`; password grant is not supported.
- `/SportsHub` is anonymous and receive-only; staff publish commands are isolated at `/SportsHub/admin` under `McpAccess`.
- The fallback authorization policy requires authentication. Public MVC controllers must explicitly use `[AllowAnonymous]`.
- External OAuth providers are registered only when both credentials are configured. Sensitive authentication, MCP, and login paths have fixed-window rate limits.
- MCP bearer tokens require the `mcp` scope and include client binding (`azp`); JWT security-stamp validation rejects tokens after a security-stamp change.
- VS Code launches `SportsDay Web (Development)` from `.vscode/launch.json` on HTTPS 7260 and HTTP 5260; the `test` task runs the solution test suite.
- Admin tournament create and edit POST actions explicitly bind `AgeDate`, which controls participant age and class-group assignment.
- `update_participant` is available through MCP for personal details and notes; it authorizes the participant's existing house and uses `ParticipantService` to recalculate age/classification.
- `update_tournament` is available through MCP to administrators for a tournament's name, tournament date, and age calculation date; activation remains a separate MCP operation.
- `update_event` and `update_event_template` are administrator-only MCP tools. Event updates preserve the tournament association; template updates apply all configurable event settings.
- `update_house` and `update_result` are administrator-only MCP tools. Result updates recalculate points from the event point system and broadcast the updated result through `SportsHub`.
- Administrator MCP tools manage house leaders, list Identity users with roles, manage announcements, event updates, and event class groups, and rebuild standings scoped by tournament, division, and house.
