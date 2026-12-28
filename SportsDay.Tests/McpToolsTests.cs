using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.McpTools;
using SportsDay.Web.Hubs;
using Xunit;

namespace SportsDay.Tests
{
    public class McpToolsTests
    {
        private Mock<UserManager<IdentityUser>> GetMockUserManager()
        {
            var store = new Mock<IUserStore<IdentityUser>>();
            return new Mock<UserManager<IdentityUser>>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        }

        private McpUserContext CreateAdminUserContext()
        {
            var userManagerMock = GetMockUserManager();
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "admin-123"),
                new Claim(ClaimTypes.Name, "admin@sportsday.com"),
                new Claim(ClaimTypes.Role, "Administrator")
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var claimsPrincipal = new ClaimsPrincipal(identity);

            var httpContext = new DefaultHttpContext { User = claimsPrincipal };
            var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
            httpContextAccessorMock.Setup(x => x.HttpContext).Returns(httpContext);

            return new McpUserContext(httpContextAccessorMock.Object, userManagerMock.Object);
        }

        private McpAuthorizationService CreateAuthorizationService(McpUserContext userContext)
        {
            return new McpAuthorizationService(
                userContext,
                new Mock<IHouseAuthorizationService>().Object,
                NullLogger<McpAuthorizationService>.Instance);
        }

        private IHubContext<SportsHub> CreateHubContext()
        {
            var clientProxyMock = new Mock<IClientProxy>();
            clientProxyMock
                .Setup(client => client.SendCoreAsync(It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var hubClientsMock = new Mock<IHubClients>();
            hubClientsMock.Setup(clients => clients.All).Returns(clientProxyMock.Object);

            var hubContextMock = new Mock<IHubContext<SportsHub>>();
            hubContextMock.Setup(context => context.Clients).Returns(hubClientsMock.Object);
            return hubContextMock.Object;
        }

        private McpUserContext CreateViewerUserContext()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "viewer-123"),
                new Claim(ClaimTypes.Name, "viewer@sportsday.com"),
                new Claim(ClaimTypes.Role, "Viewer")
            };
            var httpContextAccessorMock = new Mock<IHttpContextAccessor>();
            httpContextAccessorMock
                .Setup(x => x.HttpContext)
                .Returns(new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")) });

            return new McpUserContext(httpContextAccessorMock.Object, GetMockUserManager().Object);
        }

        [Fact]
        public void McpAuthorizationService_ViewerCannotPerformAdministratorOperation()
        {
            var userContext = CreateViewerUserContext();

            Assert.Throws<UnauthorizedAccessException>(
                () => CreateAuthorizationService(userContext).RequireAdministrator("create_tournament"));
        }

        [Fact]
        public void McpDocumentationResource_ReturnsThePackagedToolCatalogue()
        {
            var documentation = new McpDocumentationResource().GetMcpToolsDocumentation();

            Assert.Contains("# SportsDay MCP server", documentation);
            Assert.Contains("sportsday://documentation/mcp-tools", documentation);
            Assert.Contains("## Tool catalogue", documentation);
        }

        [Fact]
        public async Task TournamentMcpTools_GetActiveTournament_ReturnsActiveTournament()
        {
            // Arrange
            var tournamentServiceMock = new Mock<ITournamentService>();
            var expected = new Tournament { Id = Guid.NewGuid(), Name = "Sports Day 2026", IsActive = true };
            tournamentServiceMock.Setup(s => s.GetActiveTournamentAsync()).ReturnsAsync(expected);

            var userContext = CreateAdminUserContext();
            var tools = new TournamentMcpTools(tournamentServiceMock.Object, userContext, CreateAuthorizationService(userContext));

            // Act
            var result = await tools.GetActiveTournamentAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Sports Day 2026", result!.Name);
            Assert.True(result.IsActive);
        }

        [Fact]
        public async Task TournamentMcpTools_CreateTournament_AdminUser_Succeeds()
        {
            // Arrange
            var tournamentServiceMock = new Mock<ITournamentService>();
            var userContext = CreateAdminUserContext();
            var tools = new TournamentMcpTools(tournamentServiceMock.Object, userContext, CreateAuthorizationService(userContext));

            // Act
            var tournament = await tools.CreateTournamentAsync("Annual Sports Meet", DateTime.Now);

            // Assert
            Assert.NotNull(tournament);
            Assert.Equal("Annual Sports Meet", tournament.Name);
            Assert.Equal("admin@sportsday.com", tournament.CreatedBy);
            tournamentServiceMock.Verify(s => s.CreateTournamentAsync(It.IsAny<Tournament>()), Times.Once);
        }

        [Fact]
        public async Task TournamentMcpTools_UpdateTournament_AdminUser_UpdatesTournament()
        {
            // Arrange
            var tournament = new Tournament
            {
                Id = Guid.NewGuid(),
                Name = "Sports Day 2026",
                TournamentDate = new DateTime(2026, 6, 1),
                AgeDate = new DateTime(2026, 1, 1)
            };
            var tournamentServiceMock = new Mock<ITournamentService>();
            tournamentServiceMock.Setup(s => s.GetTournamentByIdAsync(tournament.Id)).ReturnsAsync(tournament);

            var userContext = CreateAdminUserContext();
            var tools = new TournamentMcpTools(tournamentServiceMock.Object, userContext, CreateAuthorizationService(userContext));

            // Act
            var result = await tools.UpdateTournamentAsync(
                tournament.Id,
                "Sports Day 2027",
                new DateTime(2027, 6, 1),
                new DateTime(2027, 1, 1));

            // Assert
            Assert.Same(tournament, result);
            Assert.Equal("Sports Day 2027", tournament.Name);
            Assert.Equal(new DateTime(2027, 6, 1), tournament.TournamentDate);
            Assert.Equal(new DateTime(2027, 1, 1), tournament.AgeDate);
            Assert.Equal("admin@sportsday.com", tournament.UpdatedBy);
            tournamentServiceMock.Verify(s => s.UpdateTournamentAsync(tournament), Times.Once);
        }

        [Fact]
        public async Task EventMcpTools_GetEventsInActiveTournament_ReturnsList()
        {
            // Arrange
            var eventServiceMock = new Mock<IEventService>();
            var events = new List<Event>
            {
                new Event { Id = Guid.NewGuid(), Name = "100m Dash", EventNumber = 1 }
            };
            eventServiceMock.Setup(s => s.GetByActiveTournamentAsync()).ReturnsAsync(events);

            var userContext = CreateAdminUserContext();
            var tools = new EventMcpTools(
                eventServiceMock.Object,
                new Mock<IParticipantService>().Object,
                userContext,
                CreateAuthorizationService(userContext),
                CreateHubContext());

            // Act
            var result = await tools.GetEventsInActiveTournamentAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
        }

        [Fact]
        public async Task EventMcpTools_UpdateEvent_AdminUser_UpdatesEvent()
        {
            // Arrange
            var evt = new Event
            {
                Id = Guid.NewGuid(),
                TournamentId = Guid.NewGuid(),
                Name = "100m Dash",
                EventNumber = 1,
                GenderGroup = DivisionType.Boys,
                ClassGroupNumber = 4,
                Category = "Track",
                Type = EventType.Speed,
                PointSystem = "9,7,6,5,4,3,2,1"
            };
            var eventServiceMock = new Mock<IEventService>();
            eventServiceMock.Setup(s => s.GetByIdAsync(evt.Id)).ReturnsAsync(evt);

            var userContext = CreateAdminUserContext();
            var tools = new EventMcpTools(
                eventServiceMock.Object,
                new Mock<IParticipantService>().Object,
                userContext,
                CreateAuthorizationService(userContext),
                CreateHubContext());

            // Act
            var result = await tools.UpdateEventAsync(
                evt.Id, "200m Dash", 2, DivisionType.Girls, 3, "Track", EventType.Speed,
                "10,8,6", 14, 16, 2, EventStatus.Scheduled, true,
                new DateTime(2027, 6, 1, 9, 0, 0), 25.5m, "Jane Doe");

            // Assert
            Assert.Same(evt, result);
            Assert.Equal("200m Dash", evt.Name);
            Assert.Equal(2, evt.EventNumber);
            Assert.Equal(DivisionType.Girls, evt.GenderGroup);
            Assert.Equal(3, evt.ClassGroupNumber);
            Assert.Equal(14, evt.ParticipantMaxAge);
            Assert.Equal(16, evt.ParticipantLimit);
            Assert.Equal(2, evt.MaxParticipantsPerHouse);
            Assert.True(evt.IsPublished);
            Assert.Equal("admin@sportsday.com", evt.UpdatedBy);
            eventServiceMock.Verify(s => s.UpdateAsync(evt), Times.Once);
        }

        [Fact]
        public async Task EventTemplateMcpTools_UpdateTemplate_AdminUser_UpdatesTemplate()
        {
            // Arrange
            var template = new EventTemplate
            {
                Id = Guid.NewGuid(),
                Name = "100m Dash",
                ClassGroupNumber = 4,
                GenderGroup = DivisionType.Boys,
                Category = "Track",
                Type = EventType.Speed,
                PointSystem = "9,7,6,5,4,3,2,1"
            };
            var templateServiceMock = new Mock<IEventTemplateService>();
            templateServiceMock.Setup(s => s.GetByIdAsync(template.Id)).ReturnsAsync(template);
            templateServiceMock.Setup(s => s.UpdateAsync(template)).ReturnsAsync(template);

            var userContext = CreateAdminUserContext();
            var tools = new EventTemplateMcpTools(
                templateServiceMock.Object,
                userContext,
                CreateAuthorizationService(userContext));

            // Act
            var result = await tools.UpdateTemplateAsync(
                template.Id, "200m Dash", 3, DivisionType.Girls, "Track", EventType.Speed,
                14, 16, 2, "10,8,6", true, 25.5m, "Jane Doe", 2026,
                "New record", "Updated template");

            // Assert
            Assert.Same(template, result);
            Assert.Equal("200m Dash", template.Name);
            Assert.Equal(3, template.ClassGroupNumber);
            Assert.Equal(14, template.ParticipantMaxAge);
            Assert.Equal(16, template.ParticipantLimit);
            Assert.Equal(2, template.MaxParticipantsPerHouse);
            Assert.Equal("Updated template", template.Description);
            Assert.Equal("admin@sportsday.com", template.UpdatedBy);
            templateServiceMock.Verify(s => s.UpdateAsync(template), Times.Once);
        }

        [Fact]
        public async Task HouseMcpTools_UpdateHouse_AdminUser_UpdatesHouse()
        {
            // Arrange
            var house = new House { Id = 1, Name = "Blue", Color = "#0000FF", ColorName = "Blue" };
            var houseServiceMock = new Mock<IHouseService>();
            houseServiceMock.Setup(s => s.GetByIdAsync(house.Id)).ReturnsAsync(house);

            var userContext = CreateAdminUserContext();
            var tools = new HouseMcpTools(
                houseServiceMock.Object,
                userContext,
                CreateAuthorizationService(userContext));

            // Act
            var result = await tools.UpdateHouseAsync(1, "Gold", "#FFD700", "Gold", "https://example.test/gold.png");

            // Assert
            Assert.Same(house, result);
            Assert.Equal("Gold", house.Name);
            Assert.Equal("#FFD700", house.Color);
            Assert.Equal("Gold", house.ColorName);
            Assert.Equal("admin@sportsday.com", house.UpdatedBy);
            houseServiceMock.Verify(s => s.UpdateAsync(house), Times.Once);
        }

        [Fact]
        public async Task ResultMcpTools_UpdateResult_AdminUser_UpdatesAndBroadcastsResult()
        {
            // Arrange
            var result = new Result
            {
                Id = Guid.NewGuid(),
                Event = new Event { Name = "100m Dash" },
                Participant = new Participant { FirstName = "Jane", LastName = "Doe" },
                Placement = 1,
                Points = 9
            };
            var resultServiceMock = new Mock<IResultService>();
            resultServiceMock
                .Setup(s => s.UpdateResultAsync(
                    result.Id,
                    It.IsAny<Guid>(),
                    1,
                    1,
                    12.5m,
                    null,
                    true,
                    "admin@sportsday.com"))
                .ReturnsAsync(result);

            var userContext = CreateAdminUserContext();
            var tools = new ResultMcpTools(
                resultServiceMock.Object,
                userContext,
                CreateAuthorizationService(userContext),
                CreateHubContext());

            // Act
            var updatedResult = await tools.UpdateResultAsync(
                result.Id,
                Guid.NewGuid(),
                1,
                1,
                12.5m,
                true);

            // Assert
            Assert.Equal(result.Id, updatedResult.Id);
            Assert.Equal("100m Dash", updatedResult.EventName);
            Assert.Equal("Jane Doe", updatedResult.ParticipantName);
            resultServiceMock.VerifyAll();
        }

        [Fact]
        public async Task ParticipantMcpTools_ListAllParticipants_ReturnsParticipants()
        {
            // Arrange
            var participantServiceMock = new Mock<IParticipantService>();
            var participants = new List<Participant>
            {
                new Participant { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe", HouseId = 1 }
            };
            participantServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(participants);

            var userContext = CreateAdminUserContext();
            var tools = new ParticipantMcpTools(
                participantServiceMock.Object,
                userContext,
                CreateAuthorizationService(userContext));

            // Act
            var result = await tools.ListAllParticipantsAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
        }

        [Fact]
        public async Task ParticipantMcpTools_UpdateParticipant_AssignsSubmittedDetailsAndUsesService()
        {
            // Arrange
            var participant = new Participant
            {
                Id = Guid.NewGuid(),
                HouseId = 1,
                FirstName = "John",
                LastName = "Doe",
                DateOfBirth = new DateTime(2010, 1, 1),
                GenderGroup = DivisionType.Boys
            };
            var participantServiceMock = new Mock<IParticipantService>();
            participantServiceMock.Setup(s => s.GetByIdAsync(participant.Id)).ReturnsAsync(participant);

            var userContext = CreateAdminUserContext();
            var tools = new ParticipantMcpTools(
                participantServiceMock.Object,
                userContext,
                CreateAuthorizationService(userContext));

            // Act
            var result = await tools.UpdateParticipantAsync(
                participant.Id,
                "Jane",
                "Smith",
                new DateTime(2011, 2, 2),
                DivisionType.Girls,
                "Updated note");

            // Assert
            Assert.Equal(participant.Id, result.Id);
            Assert.Equal("Jane", result.FirstName);
            Assert.Equal("Smith", result.LastName);
            Assert.Equal("Jane", participant.FirstName);
            Assert.Equal("Smith", participant.LastName);
            Assert.Equal(new DateTime(2011, 2, 2), participant.DateOfBirth);
            Assert.Equal(DivisionType.Girls, participant.GenderGroup);
            Assert.Equal("Updated note", participant.Notes);
            Assert.Equal("admin@sportsday.com", participant.UpdatedBy);
            participantServiceMock.Verify(s => s.UpdateAsync(participant), Times.Once);
        }
    }
}
