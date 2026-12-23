# Project review (2026-12-23)

This review is based on source inspection and `dotnet test SportsDay.sln --no-restore`. The solution built and all 11 existing tests passed. Findings below describe the code at review time; they are not claims that fixes have been implemented.

## Priority findings

1. **High — known vulnerable packages.** Restore/build reports high-severity advisories for `Microsoft.Bcl.Cryptography` 10.0.3 and `System.Security.Cryptography.Pkcs` 10.0.12, plus moderate advisories for Identity packages. Update to a patched compatible release and verify the dependency graph before deployment.
2. **High — Terraform deploys the wrong runtime and is incomplete.** The projects target .NET 10, but `terraform/main.tf` configures the App Service stack as `.NET 8.0`. It references `data.azurerm_client_config.current` without declaring that data source, and creates Key Vault and Application Insights without giving the web app a managed identity, Key Vault access, or an Application Insights connection string. Correct the runtime and complete/validate the deployment wiring before using this plan.
3. **High — production startup silently continues after database migration/seeding failures.** `Program.cs` logs and swallows initialization exceptions. The application can begin serving traffic with an incomplete or outdated schema. Fail startup or make deployment migrations an explicit, monitored release step.
4. **High — duplicate database initialization paths.** Startup calls `MigrateAsync`, then `DbInitializer.Initialize` calls both `EnsureCreatedAsync` and `MigrateAsync`. `EnsureCreated` must not be combined with migrations for a managed relational database. Keep one migration path.
5. **Medium — race-prone business invariants are not database-enforced.** Event number uniqueness, one active tournament, unique participant registration per event, and one house-leader assignment per user are implemented or assumed in service/controller code without corresponding unique indexes. Concurrent requests can create inconsistent data.
6. **High — the Admin tournament form discards `AgeDate`.** Create and edit views collect `AgeDate`, but both controller POST actions bind only `Id, Name, TournamentDate, IsActive`. Consequently the required value is saved as `DateTime.MinValue` (or overwritten with it), breaking age calculations for those tournaments. Include and validate `AgeDate` in the binding/view model before relying on classification.
7. **Medium — event/participant classification remains unfinished.** Source contains TODOs in event and house-leader participant controllers. `AgeGroup` is still a persisted legacy string, and callers can supply `ClassGroupNumber`; automatic class assignment/validation is not consistently enforced.
8. **Medium — MCP feature coverage is incomplete.** The server has no mutation tools for result entry, announcements, event status/publishing, house CRUD, class groups, or developer functions, despite the project rule requiring MCP tools for all system functions. Its authenticated read tools can expose all participants and results to any MCP-authorized role.
9. **Medium — the authorization-code store is local memory.** OAuth codes are lost on restart and do not work across multiple application instances. Use a protected distributed store when scaling out.

## Maintainability and quality findings

- The test project has 11 tests and includes a placeholder `UnitTest1.cs`; coverage is far below the stated 70% goal. There are no evident service-suite, MVC integration, or SignalR invocation tests for the risks above.
- The build emits numerous nullable-reference warnings in house-leader controllers/views, admin views, `Program.cs`, and `OAuthController`. Address the user-ID and model null paths rather than suppressing them.
- Read-only queries are inconsistent: several services track entities even where no update follows, contrary to the project convention to use `AsNoTracking()`.
- `EventTemplate.AgeGroup` is marked with a TODO for removal, and its XML documentation has a duplicate closing tag. Resolve the model migration rather than allowing two competing classification representations.
- Azure SignalR configuration is present but commented out, so the configured `Azure:SignalR:ConnectionString` is currently unused. Terraform/deployment documentation should not imply Azure SignalR is active until it is enabled and tested.
- Documentation before this review claimed a password OAuth grant. The MCP and authentication documents now describe the inspected implementation; other older feature documents should be treated as background until their UI claims are revalidated.

## Recommended order

1. Patch vulnerable dependencies and correct the Terraform runtime and production secret/telemetry wiring.
2. Correct migration/startup behavior and add database constraints/migrations for core invariants.
3. Complete age/class validation and MCP coverage/least-privilege decisions.
4. Add security, service, hub, and integration tests; fail CI on warnings and vulnerability findings once remediated.
