# Sports Day Manager Memory

- The solution targets .NET 10 and contains `SportsDay.Lib`, `SportsDay.Web`, and `SportsDay.Tests`.
- `SportsDay.Lib` owns EF Core data access, entities, and service interfaces/implementations; `SportsDay.Web` owns MVC, Identity, SignalR, OAuth/JWT endpoints, and MCP tools.
- The web app maps SignalR at `/SportsHub`, MCP at `/mcp`, Swagger at `/swagger`, and tokens at `/connect/token`.
- Detailed durable project context is maintained in `.kilocode/rules/memory-bank/`.
