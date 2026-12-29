# Sports Day Manager

A .NET 10 MVC application for managing St. Jago High School's annual sports day tournament. The solution contains a core library, an ASP.NET Core MVC application, and automated tests.

> Operational status matters: read [the project review](docs/project-review.md) before deploying or extending the application. It records confirmed security, deployment, and feature gaps found on 2026-12-23.

## Features

### Public Interface
- **Live Dashboard** - Real-time leaderboards (overall and by division)
- **Event Tracking** - View all events with schedules, statuses, and results
- **House Information** - Detailed house pages with rankings, participants, and results
- **Records** - View historical and newly-set records with filtering
- **Results** - Comprehensive result viewing with statistics and filtering
- **Announcements** - Priority-based announcements with markdown support
- **Real-time Updates** - Live event updates stream via SignalR

### Administrative Interface
- **Tournament Management** - Create, activate, and manage tournaments
- **Event Templates** - Reusable event library with 150+ pre-configured track and field events
- **Event Management** - Schedule events, set point systems, track records, and progress event statuses through to scoring
- **Participant Registration** - Register participants with automatic age calculation
- **Result Entry** - Enter results with automatic point calculation and record detection
- **Announcements** - Create and manage announcements with priority levels
- **House Messages** - Send private Markdown notifications to houses and track read status
- **Background Point Standings Updates** - Queue tournament, house, athlete, and event point recalculations from the admin dashboard or MCP
- **Developer Tools** - Test data generation and cleanup (DEBUG mode only)

### House Leader Portal
- **Self-Registration** - Users can register as house leaders
- **Participant Management** - Add and edit house participants; delete only participants not assigned to events
- **Event Registration** - Register participants to events with eligibility checking
- **Dashboard** - House overview with statistics, quick actions, and linked instructions
- **Messages** - View and acknowledge messages for the selected house

### Technical Features
- **Real-time Updates** - SignalR clients receive broadcasts from the privileged staff hub
- **Automatic Calculations** - Point allocation and record detection; age/classification handling has known gaps documented in the project review
- **Role-based Access** - Administrator, Judge, Announcer, HouseLeader, Viewer roles
- **User Profiles** - Users can review account details, change their password, and set the display name shown in navigation and public house-leader listings
- **Audit Trail** - Complete tracking of all changes with user and timestamp
- **Responsive Design** - Mobile-friendly interface for on-field use
- **Safe Public Errors** - Friendly 400/404 pages that do not reveal implementation details
- **Browser Hardening** - CSP, clickjacking, content-type, referrer, and permissions-policy response headers
- **MCP Server** - Authenticated Model Context Protocol tools for tournament operations

## Prerequisites

- .NET 10.0 SDK
- Visual Studio Code or Visual Studio 2022
- SQL Server (LocalDB for development, Azure SQL for production)
- Azure subscription (for production deployment)
- SQL Server Management Studio (SSMS) or Azure Data Studio (optional)
- Terraform CLI (for infrastructure provisioning)

## Azure Resources Required

The following Azure resources are needed for production deployment:

1. Azure SQL Database
2. Azure SignalR Service
3. Azure App Service
4. Azure Key Vault
5. Azure Application Insights

## Setup Instructions

### 1. Azure Setup

1. Install Azure CLI and log in:
   ```bash
   az login
   ```

2. Create Azure resources using Terraform:
   ```bash
   cd terraform
   cp terraform.tfvars.example terraform.tfvars
   # Edit terraform.tfvars with your values
   terraform init
   terraform plan
   terraform apply
   ```

### 2. Google OAuth Setup

1. Go to [Google Cloud Console](https://console.cloud.google.com)
2. Create a new project or select an existing one
3. Enable the Google+ API
4. Create OAuth 2.0 credentials
5. Add authorized redirect URIs:
   - For local development: `https://localhost:5001/signin-google`
   - For production: `https://your-azure-app-service-url/signin-google`

### 3. Database Setup

1. Run the database setup script:
   ```bash
   sqlcmd -S your-server.database.windows.net -U your-username -P your-password -d master -i SQL/setup.sql
   ```

2. To reset the database if needed:
   ```bash
   sqlcmd -S your-server.database.windows.net -U your-username -P your-password -d master -i SQL/cleanup.sql
   ```

### 4. Application Configuration

1. Create `SportsDay.Web/appsettings.json` from the example:
   ```bash
   cp SportsDay.Web/appsettings.Example.json SportsDay.Web/appsettings.json
   ```

2. Update the following settings in appsettings.json (the app will not start without the required JWT values):
   - SQL Server connection string
   - Azure SignalR connection string
   - Google and Microsoft OAuth credentials
   - External-login allowlist (`Authentication:External`)
   - JWT settings for MCP clients (`Jwt:SecretKey`, `Jwt:Issuer`, and `Jwt:Audience`)
   - OAuth authorization-code client ID and exact redirect URIs

### 5. Running the Application

1. Build and run the application:
   ```bash
   dotnet build
   dotnet run --project SportsDay.Web
   ```

2. Access the application at `https://localhost:5001`

3. Sign in with an account provisioned through the `DefaultUsers` configuration or your Identity store. Do not use default credentials in a deployed environment.

## MCP API

The application exposes authenticated MCP tools at `/mcp`, covering tournaments, events, participants, results, houses, records, event templates, and dashboard summaries. Interactive clients use Authorization Code + PKCE at `/connect/authorize`, explicitly approve the consent screen, and exchange the resulting code at `POST /connect/token`; password grant is not supported. RFC 7591 Dynamic Client Registration is available at `POST /connect/register` for public PKCE clients, including Postman's `authorization_code` and `refresh_token` registration selection. OAuth clients, consent decisions, authorization-code hashes, and rotating refresh-token hashes are persisted in the database. Swagger is available at `/swagger` for the HTTP endpoints. Authenticated MCP clients can discover and read the deployed tool documentation at `sportsday://documentation/mcp-tools`.

Configure JWT values outside source control (user secrets locally and Azure Key Vault or App Service settings in production). The MCP endpoint accepts either a JWT Bearer token or an authenticated Identity session; tool-level permissions are enforced for write operations.

See [MCP tools](docs/mcp-tools.md) for the tool catalogue and [authentication and authorization](docs/authentication-and-authorization.md) for security configuration and flows.
See [house messages](docs/house-messages.md) for the house-message workflow and authorization model.
See [security operations](docs/security-operations.md) for monitoring, alerting, and credential-incident procedures.

### Time-bounded automated test login

For short-lived verification only, set `Authentication:AllowAutomatedTestUserUntil` to a future local date and time in secure environment configuration (for example, `2026-12-31T23:59:59`). Until that time, `admin@local` / `Admin` signs in as the first enabled Administrator; `houseleader@local` / `HouseLeader` signs in as the first enabled house leader without the Administrator role; and `user@local` / `Password123` signs in as the first enabled user without the Administrator role or a house-leader assignment. The feature is disabled when the setting is missing, invalid, or expired. Remove the setting immediately after verification; never place it in production source-controlled configuration.

## Project Structure

### SportsDay.Lib (Class Library)
Core business logic, data models, and database access layer.

- **Models/** - Domain entities
  - `Tournament.cs`, `Event.cs`, `EventTemplate.cs`
  - `Participant.cs`, `Result.cs`, `House.cs`
  - `Announcement.cs`, `EventUpdate.cs`, `HouseLeader.cs`
  - `TournamentHouseSummary.cs`, `EventClassGroup.cs`
  - `BaseEntity.cs` - Base class with audit fields

- **Services/** - Business logic services
  - `TournamentService.cs` - Tournament CRUD and activation
  - `HouseService.cs` - House management and rankings
  - `ParticipantService.cs` - Participant registration and management
  - `EventService.cs` - Event management and retrieval
  - `EventTemplateService.cs` - Template CRUD and import
  - `ResultService.cs` - Result management with filtering
  - `RecordService.cs` - Record retrieval and tracking
  - `HouseLeaderService.cs` - House leader operations
  - `DashboardService.cs` - Dashboard data aggregation
  - `EventClassGroupService.cs` - Age-based classification
  - `DeveloperService.cs` - Test data generation (DEBUG only)

- **Services/Interfaces/** - Service interfaces (I* pattern)

- **ViewModels/** - Data transfer objects for views
  - `PublicDashboardViewModel.cs`, `AdminDashboardViewModel.cs`
  - `HouseDetailsViewModel.cs`, `HouseResultsViewModel.cs`
  - `HouseLeaderDashboardViewModel.cs`
  - `RecordViewModel.cs`, `ResultViewModel.cs`

- **Data/** - Database context and initialization
  - `SportsDayDbContext.cs` - EF Core DbContext
  - `DbInitializer.cs` - Database seeding

- **Enums/** - Enumeration types
  - `DivisionType.cs`, `EventClass.cs`, `EventStatus.cs`
  - `EventType.cs`, `AnnouncementPriority.cs`

- **Extensions/** - Extension methods
  - `ServiceCollectionExtensions.cs` - Service registration
  - `IntegerExtensions.cs` - Utility extensions

### SportsDay.Web (ASP.NET Core MVC)
Web application with public, admin, and house leader interfaces.

- **Areas/Admin/** - Administrative interface
  - `Controllers/` - Admin controllers (Tournaments, Events, Results, etc.)
  - `Views/` - Admin views with dedicated layout

- **Areas/HouseLeader/** - House Leader portal
  - `Controllers/` - Dashboard, Participants, Events controllers
  - `Views/` - House leader views with dedicated layout

- **Areas/Identity/** - Authentication pages

- **Controllers/** - Public-facing controllers
  - `DashboardController.cs` - Public dashboard
  - `EventController.cs`, `HouseController.cs`
  - `RecordController.cs`, `ResultController.cs`
  - `AnnouncementController.cs`, `ParticipantController.cs`

- **Views/** - Razor views for public interface
  - `Dashboard/`, `Event/`, `House/`
  - `Record/`, `Result/`, `Announcement/`
  - `Shared/` - Layouts and partial views

- **Hubs/** - SignalR hubs
  - `SportsHub.cs` - Real-time communication hub

- **wwwroot/** - Static files
  - `css/` - Stylesheets
  - `js/` - JavaScript files
  - `lib/` - Third-party libraries

- **Filters/** - Action filters
  - `HouseLeaderHouseFilter.cs` - House ownership verification

### Documentation (docs/)
- `age-calculation.md` - Age calculation system
- `developer-module.md` - Developer tools documentation
- `event-class-groups.md` - Class group system
- `event-templates.md` - Event template feature
- `house-leader-area.md` - House leader portal
- `self-registration.md` - Self-registration features
- `mcp-tools.md` - MCP endpoint, authentication, and tool catalogue
- `authentication-and-authorization.md` - Authentication flows, authorization boundaries, and production configuration
- `security-operations.md` - Monitoring, credential incidents, and routine security operations
- `project-review.md` - Confirmed implementation gaps and remediation priorities (2026-12-23)

## Default Data

### Houses (6 Permanent Houses)
1. **Beckford** - Red (#FF0000)
2. **Bell** - Green (#006400)
3. **Campbell** - Orange (#FFA500)
4. **Nuttall** - Purple (#800080)
5. **Smith** - Blue (#0000FF)
6. **Wortley** - Yellow (#FFFF00)

### Divisions (Gender Groups)
- **Boys** - Male participants
- **Girls** - Female participants
- **Open** - All genders eligible

### Event Classes (Age-Based)
- **Open (Class 0)** - No age limit
- **Class 1** - Ages 19 and under
- **Class 2** - Ages 16 and under
- **Class 3** - Ages 14 and under
- **Class 4** - Ages 12 and under

### Event Categories
- **Track** - Running events (100m, 200m, 400m, 800m, 1500m, 3000m, hurdles, relays)
- **Field** - Jumping and throwing events (high jump, long jump, triple jump, shot put, discus, javelin)

### Point Systems
- **Individual Events**: 9, 7, 6, 5, 4, 3, 2, 1 (8 places)
- **Relay Events**: 12, 10, 9, 8, 7, 6, 1 (7 places)

### User Roles
- **Administrator** - Full system access
- **Judge** - Result entry and event management
- **Announcer** - Announcement creation
- **HouseLeader** - House participant management
- **Viewer** - Read-only access

## Key Features Documentation

### Event Templates
Reusable event configurations that can be imported into tournaments. A SQL script can populate a standard template set. See [`docs/event-templates.md`](docs/event-templates.md) for details.

### Event Statuses
Event lifecycle states and their use are described in [`docs/event-statuses.md`](docs/event-statuses.md).

### Age Calculation
Participant ages are intended to use the tournament's AgeDate. See [`docs/age-calculation.md`](docs/age-calculation.md) for the current implementation caveat.

### House Leader Portal
Dedicated area for house leaders to manage participants and event registrations. See [`docs/house-leader-area.md`](docs/house-leader-area.md) for details.

### Developer Tools
Test data generation and cleanup tools (DEBUG mode only). See [`docs/developer-module.md`](docs/developer-module.md) for details.

### Event Class Groups
Age-based classification system with automatic participant assignment. See [`docs/event-class-groups.md`](docs/event-class-groups.md) for details.

## Common Tasks

### Creating a Tournament
1. Navigate to Admin > Tournaments > Create
2. Enter tournament name and date
3. Set Age Date (for participant age calculations)
4. Activate the tournament

### Importing Events
1. Navigate to Admin > Event Templates > Import
2. Select templates by class, gender, or individually
3. Click "Import Selected" or "Import All"
4. Events are created in the active tournament

### Registering Participants
**As Administrator:**
1. Navigate to Admin > Participants > Create
2. Fill in participant details
3. Age is automatically calculated from date of birth
4. The system assigns the next participant number for that tournament; it is not editable and restarts at 1 for each tournament.

**As House Leader:**
1. Navigate to House Leader Portal
2. Register as house leader (if not already)
3. Click "Add Participant"
4. Fill in participant details

### Entering Results
1. Navigate to Admin > Events
2. Click "Enter Results" on an event
3. Select participant and enter placement or time/distance
4. Points are automatically calculated
5. New records are automatically detected
6. Real-time updates broadcast to all clients

### Viewing Records and Results
**Records:**
- Navigate to Records from main menu
- Filter by division, class, category, or year
- Toggle between new records, existing records, or all

**Results:**
- Navigate to Results from main menu
- Filter by division, class, category, house, or event
- View statistics dashboard for tournament metrics

## Development

### Running in Development Mode
```bash
# Set environment to Development
export ASPNETCORE_ENVIRONMENT=Development  # Linux/Mac
set ASPNETCORE_ENVIRONMENT=Development     # Windows

# Run the application
dotnet run --project SportsDay.Web
```

### Using Developer Tools
1. Ensure running in Development mode
2. Navigate to Admin > Developer (yellow link)
3. Generate test data in order:
   - Generate Events
   - Generate Participants
   - Generate Participation
   - Generate Results
4. Use cleanup actions to remove test data

### Database Migrations
```bash
# Create a new migration
dotnet ef migrations add MigrationName --project SportsDay.Lib --startup-project SportsDay.Web

# Apply migrations
dotnet ef database update --project SportsDay.Lib --startup-project SportsDay.Web

# Generate SQL script
dotnet ef migrations script --project SportsDay.Lib --startup-project SportsDay.Web --output migration.sql
```

## Architecture

The application follows a layered architecture:
- **Presentation Layer**: ASP.NET Core MVC (SportsDay.Web)
- **Business Logic Layer**: Services (SportsDay.Lib/Services)
- **Data Access Layer**: EF Core (SportsDay.Lib/Data)
- **Real-time Layer**: SignalR (SportsHub)

See [`.kilocode/rules/memory-bank/architecture.md`](.kilocode/rules/memory-bank/architecture.md) for detailed architecture documentation.

## Technology Stack

- **.NET 10.0** - Framework
- **ASP.NET Core MVC** - Web framework
- **Entity Framework Core 10.0.12** - ORM
- **SQL Server** - Database
- **SignalR** - Real-time communication
- **Bootstrap 5** - UI framework
- **jQuery** - JavaScript library
- **Markdig** - Markdown parsing
- **Humanizer.Core** - Date/time formatting

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Test thoroughly
5. Submit a pull request

## License

This project is proprietary software for St. Jago High School.

## Support

For issues or questions, please contact the development team or create an issue in the repository.
