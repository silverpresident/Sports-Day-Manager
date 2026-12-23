# MCP Server & OAuth 2.0 Integration Status

## Overview
This document records the delivered MCP server: `ModelContextProtocol.AspNetCore`, JWT/Identity authentication, and modular tools covering the implemented tournament functions.

---

## Sprint 1: Setup, OAuth 2.0 / JWT Authentication & Infrastructure
- [x] Create implementation plan document (`docs/mcp-implementation-plan.md`).
- [x] Update `AGENTS.md` to mandate MCP tools for all system functions.
- [x] Add `ModelContextProtocol.AspNetCore` and `Microsoft.AspNetCore.Authentication.JwtBearer` NuGet packages to `SportsDay.Web.csproj`.
- [x] Implement `OAuthController` in `SportsDay.Web/Controllers/OAuthController.cs` providing:
  - `GET /connect/authorize` and `POST /connect/token`: authorization-code flow with PKCE (`S256`) and a separately configured client-credentials flow. Password grant is not supported.
  - `GET /connect/userinfo`: Authenticated user info endpoint.
- [x] Configure JWT Bearer Authentication and JWT options in `SportsDay.Web/Program.cs` and `appsettings.json`.
- [x] Verify build with `dotnet build`.

---

## Sprint 2: MCP Server Endpoint & Tools Architecture
- [x] Configure MCP Server middleware and HTTP endpoint (`/mcp`) in `SportsDay.Web/Program.cs`.
- [x] Secure `/mcp` endpoint using JWT Bearer or Identity-cookie authentication to ensure tools act on behalf of authenticated users.
- [x] Create `SportsDay.Web/McpTools/` directory for modular tool classes.
- [x] Define helper base/context accessor (`McpUserContext.cs`) for extracting user identity (`ClaimsPrincipal` / User ID / Roles) within MCP tools.

---

## Sprint 3: Modular Tool Implementation across All System Functions
Group related tools in separate files under `SportsDay.Web/McpTools/`:
- [x] `TournamentMcpTools.cs`: Tournaments (Get active, list, get by ID, create, set active).
- [x] `EventMcpTools.cs`: Events (List active, get by ID, create, eligible participants, add/remove participant).
- [x] `ParticipantMcpTools.cs`: Participants (List, get by house, get by ID, create, delete).
- [x] `ResultMcpTools.cs`: Results (Get all, get by event, get by house, get top results, statistics).
- [x] `HouseMcpTools.cs`: Houses & House Leaders (List houses, get house rankings, get house details, list house leaders, assign leader).
- [x] `RecordMcpTools.cs`: Sports Day Records (Get existing records, get new records, get record by event).
- [x] `EventTemplateMcpTools.cs`: Event Templates (List active templates, create template, import to tournament).
- [x] `DashboardMcpTools.cs`: Dashboard & Leaderboards (Admin dashboard summary, public dashboard summary).
- [x] Register all tool classes with MCP Server in `SportsDay.Web/Program.cs`.
- [x] Verify build with `dotnet build`.

---

## Sprint 4: Documentation, Verification & Pre-commit
- [x] Create `docs/mcp-tools.md` itemizing the MCP endpoint, authentication, tool functions, and authorization model.
- [x] Run `dotnet test` to verify all unit & integration tests pass.
- [x] Complete pre-commit checks.
- [x] Submit changes.
