# SportsDay.Web Memory

- Owns public MVC controllers, Admin and HouseLeader areas, Identity UI, SignalR hub, MCP tools, and application startup.
- `Program.cs` configures Identity, JWT bearer auth, Google authentication, Swagger, SignalR, MCP, migrations, and seeding.
- MCP tools are grouped by domain in `McpTools/`; `/mcp` requires an authenticated JWT or Identity session and acts as the current user.
- JWT configuration is mandatory at startup; production secrets and OAuth client credentials must come from secure configuration, with no signing-key fallback.
- `/mcp` and `/SportsHub` require the `McpAccess` policy. MCP mutations enforce administrator or house-ownership authorization through `McpAuthorizationService`.
- New external users are denied unless their email or domain is listed in `Authentication:External`; Google and Microsoft providers are configured independently.
