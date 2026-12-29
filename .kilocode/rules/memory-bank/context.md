# Sports Day Manager - Current Context

## Current State

Sports Day Manager is a .NET 10.0 MVC application comprising `SportsDay.Web`, `SportsDay.Lib`, and `SportsDay.Tests`. It provides public, admin, and house-leader interfaces, SignalR updates, and an authenticated MCP endpoint at `/mcp`. The application applies EF Core migrations and database initialization at startup.

The MCP implementation exposes domain-specific tools for tournaments, events, participants, results, houses, records, templates, and dashboards. It accepts an authenticated Identity session or a JWT obtained from `POST /connect/token`; the tool classes use `McpUserContext` to apply the caller's identity and roles. Swagger is exposed at `/swagger`.

## Recent Work (December 2026)

### MCP Server and API Support
- Added `ModelContextProtocol.AspNetCore` and registered eight MCP tool classes in `Program.cs`.
- Added JWT bearer authentication plus `/connect/token` (password and client-credentials grants) and `/connect/userinfo` endpoints.
- Secured `/mcp` with JWT or Identity-cookie authorization and added `McpUserContext` for caller identity/role access.
- Added Swagger UI and MCP unit tests in `SportsDay.Tests/McpToolsTests.cs`.
- Added startup database migration before `DbInitializer.Initialize`.
- Updated README and MCP documentation to describe the authenticated endpoint and configuration requirements.
- Added `Jwt` placeholder settings (`Secret`, `Issuer`, `Audience`, and `ExpiryMinutes`) to `SportsDay.Web/appsettings.Example.json`.
- Verified `dotnet build SportsDay.sln --no-restore` succeeds with 0 errors on December 22, 2026. Existing dependency-vulnerability, redundant-package, and nullable-reference warnings remain.

## Earlier Work (December 2025)

### Core Infrastructure
- Initial project structure with two projects: SportsDay.Lib and SportsDay.Web
- Database schema implemented with SQL Server support
- Core entities and models established with BaseEntity pattern
- Complete service layer with interface-based design
- All services registered via ServiceCollectionExtensions.AddSportsDayServices()
- SignalR integration for real-time updates (self-hosted)
- Comprehensive audit trail with CreatedBy/UpdatedBy tracking

### Service Layer Implementation
- **TournamentService** - Tournament CRUD and activation logic
- **HouseService** - House management with rankings and statistics
- **ParticipantService** - Participant registration with automatic age calculation
- **EventService** - Event management and retrieval
- **EventTemplateService** - Template CRUD and import functionality
- **ResultService** - Result management with comprehensive filtering
- **RecordService** - Record retrieval from Events and Results
- **HouseLeaderService** - House leader operations and verification
- **DashboardService** - Dashboard data aggregation
- **EventClassGroupService** - Age-based classification with caching
- **DeveloperService** - Test data generation (DEBUG only)

### Event Templates Feature
- Created EventTemplate entity model with RecordSettingYear and RecordNote fields
- EventTemplate stores reusable event configurations independent of tournaments
- Admin EventTemplatesController with full CRUD operations
- Import functionality to copy templates into active tournament (selective or bulk)
- SQL scripts for table creation and population with 150+ Jamaican track and field events
- Comprehensive UI with filtering, bulk selection, and import capabilities
- Pre-populated with track events (sprints, distance, hurdles, relays) and field events (jumps, throws)

### Developer Module
- IDeveloperService interface and DeveloperService implementation
- Admin DeveloperController with data generation and cleanup actions
- Developer dashboard view with tournament statistics
- Only available in DEBUG/Development mode (compile-time and runtime protection)
- Generate Events (with random records), Participants, Participation, and Results
- Results generation includes new record detection and EventUpdate creation
- Delete all Results, Participation, Participants, and Events
- Documentation in docs/developer-module.md

### House Views Restructured
- Extended IHouseService with methods for house details, rankings, and results
- Created three specialized ViewModels:
  - **HouseDetailsViewModel** - House info, leaders, rankings, leaderboard, event results
  - **HouseResultsViewModel** - Members with event participation, filtering, statistics
  - **HouseParticipantsViewModel** - Simple participant list
- Public HouseController with five actions: Index, Details, Participation, Results, Participants
- **House Details** (`/House/Details/{id}`) - Comprehensive house overview
- **House Participation** (`/House/Participation/{id}`) - Expandable accordion for event participation
- **House Results** (`/House/Results/{id}`) - Active-tournament event results for the selected house
- **House Participants** (`/House/Participants/{id}`) - Simple table listing

### House Leader Area
- Created dedicated HouseLeader area with separate controllers and views
- **HouseLeaderBaseController** - Base with `[Area("HouseLeader")]` and role authorization
- **DashboardController** - Main dashboard, house leader registration/unregistration
- **ParticipantsController** - Full CRUD for house participants (Add, Edit, Delete)
- **EventsController** - View events, register/unregister participants to events
- Created ViewModels: HouseLeaderDashboardViewModel, HouseLeaderEventViewModel, HouseLeaderEventsViewModel, RegisterParticipantToEventViewModel, AddParticipantViewModel
- Dedicated layout (`_HouseLeaderLayout.cshtml`) with house leader portal branding
- Complete views for Dashboard, Participants, and Events management
- Documentation in docs/house-leader-area.md
- Old HouseLeaderController in Controllers folder superseded by area-based implementation

### Records and Results Viewing
- **RecordService** - IRecordService interface and RecordService implementation
- **ResultService** - IResultService interface and ResultService implementation
- **RecordController** (public) - Index and Details actions for viewing records
- **ResultController** (public) - Index, Details, ByEvent, ByHouse, and Statistics actions
- Created ViewModels: RecordViewModel, RecordsIndexViewModel, ResultViewModel, ResultsIndexViewModel, ResultStatisticsViewModel
- Records from two sources: existing records in Events and new records from Results
- Comprehensive filtering by division, class, category, house, event, and year
- Statistics dashboard showing tournament performance metrics
- Toggle between new records only, existing only, or all records

### Public Announcement System
- Created AnnouncementController in public area with Index and Details actions
- Index view displays all active announcements with priority-based styling
- Details view shows full announcement information with metadata
- Added navigation links in Dashboard, Quick Links, and main navigation menu
- Real-time updates via SignalR for announcement changes
- Comprehensive logging with ILogger
- Markdown support for announcement body content

### Age Calculation System
- Tournament AgeDate field for consistent age calculations
- Participant ages calculated based on tournament's AgeDate, not current date
- Automatic age calculation in ParticipantService (CreateAsync and UpdateAsync)
- Age calculation in both Admin and HouseLeader participant controllers
- Documentation in docs/age-calculation.md
- SQL migration script for adding AgeDate to existing databases

### Event Class Groups
- EventClassGroup entity with database-driven classification
- IEventClassGroupService with caching (1-hour static cache)
- Automatic participant classification based on age
- Database seeding via DbInitializer
- SQL scripts for manual setup if needed
- Documentation in docs/event-class-groups.md

## Current Capabilities

The system can now:

### Tournament Management
- Create and manage multiple tournaments
- Activate one tournament at a time (enforced by unique index)
- Set tournament AgeDate for consistent age calculations
- View tournament statistics and summaries

### Event Management
- Import events from 150+ pre-configured templates
- Create custom events with point systems
- Track event status (Scheduled, InProgress, Completed, Scored, Cancelled)
- Manage event records with year and notes
- Support for track and field events across all age classes

### Participant Management
- Register participants via Admin interface
- House leaders can self-register and manage their house participants
- Automatic age calculation based on tournament AgeDate
- Automatic class group assignment based on age
- Track participant points and event participation

### Result Entry and Tracking
- Enter results with automatic point calculation
- Automatic record detection and flagging
- Create EventUpdate entries for result changes
- Real-time broadcast via SignalR
- Comprehensive result viewing with filtering
- Statistics dashboard for tournament analysis

### House Leader Portal
- Self-registration as house leader
- Dashboard with house overview and statistics
- Add, edit, and delete house participants
- View events with registration counts
- Register/unregister participants to events
- Eligibility checking based on gender and class

### Public Viewing
- Live dashboard with real-time leaderboards
- Overall and division-specific rankings
- Event schedules and details
- House information with three specialized views
- Records viewing with filtering and toggle options
- Results viewing with comprehensive filtering
- Announcements with priority-based display
- Real-time update stream

### Real-time Features
- SignalR hub for bidirectional communication
- Automatic updates for results, announcements, event status
- Fallback polling every 2 minutes
- Broadcast to all connected clients

### Developer Tools (DEBUG only)
- Generate test data (events, participants, participation, results)
- Random record generation for events
- New record detection in results
- EventUpdate creation for results
- Cleanup operations for test data
- Tournament statistics dashboard

## Known Issues and Security Follow-up

1. **JWT fallback secret** - `Program.cs` and `OAuthController` include a development fallback JWT secret. Production must explicitly configure a strong secret in Key Vault or App Service settings.
2. **Token flow** - The custom token endpoint supports password and client-credentials grants; it is not an authorization-code implementation despite earlier planning language.
3. **Azure SignalR** - Azure SignalR integration remains commented out; the application uses self-hosted SignalR.
4. **AnnouncementService** - Announcements still access `DbContext` directly rather than using a dedicated service.
5. **Authorization hardening** - Review controller authorization and anti-forgery coverage before production deployment.

## Next Steps

Potential areas for enhancement:

### High Priority
- Configure production JWT secrets, issuer, audience, and token lifetime outside source control; test MCP clients against the deployed endpoint
- Implement comprehensive logging with ILogger across all controllers
- Add error handling and validation throughout the application
- Complete Azure deployment configuration and testing
- Implement TournamentHouseSummary calculation and automatic updates

### Medium Priority
- Create AnnouncementService with IAnnouncementService interface
- Add comprehensive unit and integration tests
- Enhance UI/UX with more interactive features
- Add data validation and business rule enforcement
- Implement email notifications for house leaders

### Low Priority
- Expand developer tools with more test scenarios
- Add bulk import functionality for participants (CSV upload)
- Implement participant photos
- Add export functionality (Excel/PDF)
- Create mobile app or PWA version

## Technical Debt

- Missing anti-forgery token validation on some POST actions
- Consider splitting HouseLeaderDashboardViewModel.cs into separate ViewModel files
- Old HouseLeaderController in Controllers folder should be removed
- Some controllers could benefit from additional logging
- Consider implementing caching for frequently accessed data
- Review and optimize database queries for performance

## Documentation Status

All major features are documented:
- ✅ age-calculation.md - Age calculation system
- ✅ developer-module.md - Developer tools
- ✅ event-class-groups.md - Class group system
- ✅ event-templates.md - Event template feature
- ✅ house-leader-area.md - House leader portal
- ✅ self-registration.md - Self-registration features
- ✅ README.md - Comprehensive project overview
- ✅ Memory bank files - Architecture, context, product, tech

## Recent Documentation Update (December 2026)

- `README.md` now includes MCP setup and links to the MCP reference.
- `docs/mcp-tools.md` is the MCP tool catalogue and authentication reference.
- The project brief is intentionally maintained by the developer and was reviewed, not edited.
