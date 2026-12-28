# SportsDay.Lib Memory

- Owns domain models, `SportsDayDbContext`, EF Core migrations, service interfaces, and service implementations.
- Services are registered by `ServiceCollectionExtensions.AddSportsDayServices()` and are consumed by MVC controllers and MCP tools.
- `DbInitializer.Initialize` seeds required data after migrations run at web-app startup.
- Legacy databases created with `SQL/setup.sql` may contain a required `Participants.EventClassGroup` column. Migration `20261223000000_RemoveLegacyParticipantEventClassGroup` removes it; the supported participant classification column is `ClassGroupNumber`.
- Legacy databases created with `SQL/setup.sql` may contain a required `Events.ClassGroup` column. Migration `20261224150000_RemoveLegacyEventClassGroup` removes it; events use `ClassGroupNumber`.
- Legacy event-template setup scripts may create a required `EventTemplates.ClassGroup` column. Migration `20261224151000_RemoveLegacyEventTemplateClassGroup` removes it; templates use `ClassGroupNumber`.
- `ParticipantService` is the sole authority for participant age/classification on create and update: it uses the tournament `AgeDate` and the configured `EventClassGroup`, overwriting submitted `AgeInYears`, `AgeGroup`, and `ClassGroupNumber` values.
- When `Tournament.AgeDate` changes, `TournamentService` queues `ParticipantAgeRecalculationWorker` to recalculate every participant's age and class-group number for that tournament outside the request path.
- `AnnouncementService`, `EventUpdateService`, and `StandingSummaryService` provide CRUD for announcements/updates and rebuild persisted overall or division standings (optionally for one house).
- Public house details never expose `HouseLeader.UserId` or any Identity identifier. Result and record filter options are sourced from active-tournament events; result house options are sourced from all houses, independent of results.
- Public house details use the attached Identity user's `display_name` claim when available and otherwise render the neutral `House Leader` label; they never fall back to an Identity user name or email. A tournament with no scored results has no standings; public rank values are unavailable rather than tied at first.
- Event and event-template records, and result measurements, use SQL Server `decimal(18,4)` to retain four decimal places.
- Event and template administration forms use `EventFormViewModel` and `EventTemplateFormViewModel`; their mapping methods keep web views from binding domain entities directly.
- `ITestUserService` owns time-bounded automated-test credential matching and selects enabled users by their required administrator or house-leader state.
- `HouseMessageService` manages house-scoped Markdown messages; deletion is soft (`IsDeleted`) and normal reads exclude deleted messages.
- `PointStandingsTriggerService` queues tournament, house, participant, and event point updates; `PointStandingsUpdateWorker` executes them outside request paths and notifies clients through the host-provided notifier. Tournament and house requests are throttled per target for five minutes.
- Public dashboard leaderboard totals are calculated directly from active-tournament result points, so their display does not depend on persisted `TournamentHouseSummaries` having been rebuilt.
- OAuth client registrations, authorization-code hashes, rotating refresh-token hashes, and consent decisions are persisted through `IOAuthClientService`; startup seeds configured legacy OAuth clients into `OAuthClients`.
