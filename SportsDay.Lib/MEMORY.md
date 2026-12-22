# SportsDay.Lib Memory

- Owns domain models, `SportsDayDbContext`, EF Core migrations, service interfaces, and service implementations.
- Services are registered by `ServiceCollectionExtensions.AddSportsDayServices()` and are consumed by MVC controllers and MCP tools.
- `DbInitializer.Initialize` seeds required data after migrations run at web-app startup.
