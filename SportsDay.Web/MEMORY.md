# SportsDay.Web Memory

- Owns public MVC controllers, Admin and HouseLeader areas, Identity UI, SignalR hub, MCP tools, and application startup.
- `Program.cs` configures Identity, JWT bearer auth, Google authentication, Swagger, SignalR, MCP, migrations, and seeding.
- MCP tools are grouped by domain in `McpTools/`; `/mcp` requires an authenticated JWT or Identity session and acts as the current user.
- Production JWT configuration must come from secure configuration, not the development fallback secret.
