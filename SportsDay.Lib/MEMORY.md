# SportsDay.Lib Memory

- Owns domain models, `SportsDayDbContext`, EF Core migrations, service interfaces, and service implementations.
- Services are registered by `ServiceCollectionExtensions.AddSportsDayServices()` and are consumed by MVC controllers and MCP tools.
- `DbInitializer.Initialize` seeds required data after migrations run at web-app startup.
- Legacy databases created with `SQL/setup.sql` may contain a required `Participants.EventClassGroup` column. Migration `20261223000000_RemoveLegacyParticipantEventClassGroup` removes it; the supported participant classification column is `ClassGroupNumber`.
- `ParticipantService` is the sole authority for participant age/classification on create and update: it uses the tournament `AgeDate` and the configured `EventClassGroup`, overwriting submitted `AgeInYears`, `AgeGroup`, and `ClassGroupNumber` values.
- `AnnouncementService`, `EventUpdateService`, and `StandingSummaryService` provide CRUD for announcements/updates and rebuild persisted overall or division standings (optionally for one house).
