using System.ComponentModel;
using Microsoft.AspNetCore.SignalR;
using ModelContextProtocol.Server;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Hubs;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class EventMcpTools
    {
        private readonly IEventService _eventService;
        private readonly IParticipantService _participantService;
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;
        private readonly IHubContext<SportsHub> _hubContext;

        public EventMcpTools(
            IEventService eventService,
            IParticipantService participantService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService,
            IHubContext<SportsHub> hubContext)
        {
            _eventService = eventService;
            _participantService = participantService;
            _userContext = userContext;
            _authorizationService = authorizationService;
            _hubContext = hubContext;
        }

        [McpServerTool(Name = "list_active_tournament_events")]
        [Description("Lists all events in the active tournament.")]
        public async Task<IEnumerable<Event>> GetEventsInActiveTournamentAsync()
        {
            return await _eventService.GetByActiveTournamentAsync();
        }

        [McpServerTool(Name = "get_event_by_id")]
        [Description("Gets event details by Event ID, including details and results.")]
        public async Task<McpEventResponse?> GetEventByIdAsync(Guid eventId)
        {
            var evt = await _eventService.GetByIdWithDetailsAsync(eventId);
            return evt?.ToMcpResponse();
        }

        [McpServerTool(Name = "list_all_events")]
        [Description("Lists all events across tournaments. Requires Administrator role.")]
        public async Task<IEnumerable<Event>> GetAllEventsAsync()
        {
            _authorizationService.RequireAdministrator("list_all_events");
            return await _eventService.GetAllAsync();
        }

        [McpServerTool(Name = "get_next_event")]
        [Description("Gets the next event in the same tournament.")]
        public async Task<Event?> GetNextEventAsync(Guid eventId) => await _eventService.GetNextEventAsync(eventId);

        [McpServerTool(Name = "get_previous_event")]
        [Description("Gets the previous event in the same tournament.")]
        public async Task<Event?> GetPreviousEventAsync(Guid eventId) => await _eventService.GetPreviousEventAsync(eventId);

        [McpServerTool(Name = "create_event")]
        [Description("Creates a new event in a tournament. Requires Administrator role.")]
        public async Task<Event> CreateEventAsync(
            Guid tournamentId,
            string name,
            int eventNumber,
            DivisionType genderGroup,
            int classGroupNumber,
            string category,
            EventType type,
            DateTime? scheduledTime = null,
            decimal? record = null,
            string? recordHolder = null,
            string pointSystem = "9,7,6,5,4,3,2,1",
            int participantMaxAge = 0,
            int participantLimit = 0,
            int maxParticipantsPerHouse = 0,
            EventStatus status = EventStatus.Scheduled,
            bool isPublished = false)
        {
            _authorizationService.RequireAdministrator("create_event");

            var evt = new Event
            {
                Id = Guid.NewGuid(),
                TournamentId = tournamentId,
                Name = name,
                EventNumber = eventNumber,
                GenderGroup = genderGroup,
                ClassGroupNumber = classGroupNumber,
                Category = category,
                Type = type,
                ScheduledTime = scheduledTime,
                Record = record,
                RecordHolder = recordHolder,
                PointSystem = pointSystem,
                ParticipantMaxAge = participantMaxAge,
                ParticipantLimit = participantLimit,
                MaxParticipantsPerHouse = maxParticipantsPerHouse,
                Status = status,
                IsPublished = isPublished,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            return await _eventService.CreateAsync(evt);
        }

        [McpServerTool(Name = "update_event")]
        [Description("Updates an event without changing its tournament. Requires Administrator role.")]
        public async Task<Event> UpdateEventAsync(
            Guid eventId,
            string name,
            int eventNumber,
            DivisionType genderGroup,
            int classGroupNumber,
            string category,
            EventType type,
            string pointSystem,
            int participantMaxAge,
            int participantLimit,
            int maxParticipantsPerHouse,
            EventStatus status,
            bool isPublished,
            DateTime? scheduledTime = null,
            decimal? record = null,
            string? recordHolder = null)
        {
            _authorizationService.RequireAdministrator("update_event");

            var evt = await _eventService.GetByIdAsync(eventId)
                ?? throw new KeyNotFoundException("Event not found.");

            evt.Name = name;
            evt.EventNumber = eventNumber;
            evt.GenderGroup = genderGroup;
            evt.ClassGroupNumber = classGroupNumber;
            evt.AgeGroup = string.Empty;
            evt.Category = category;
            evt.Type = type;
            evt.PointSystem = pointSystem;
            evt.ParticipantMaxAge = participantMaxAge;
            evt.ParticipantLimit = participantLimit;
            evt.MaxParticipantsPerHouse = maxParticipantsPerHouse;
            evt.Status = status;
            evt.IsPublished = isPublished;
            evt.ScheduledTime = scheduledTime;
            evt.Record = record;
            evt.RecordHolder = recordHolder;
            evt.UpdatedBy = _userContext.UserName;

            await _eventService.UpdateAsync(evt);
            return evt;
        }

        [McpServerTool(Name = "delete_event")]
        [Description("Deletes an event. Requires Administrator role.")]
        public async Task<string> DeleteEventAsync(Guid eventId)
        {
            _authorizationService.RequireAdministrator("delete_event");
            await _eventService.DeleteAsync(eventId);
            await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", "Event", "Deleted");
            return $"Event {eventId} deleted.";
        }

        [McpServerTool(Name = "update_event_status")]
        [Description("Updates an event's status and publication state. Requires Administrator role.")]
        public async Task<Event> UpdateEventStatusAsync(Guid eventId, EventStatus status, bool isPublished)
        {
            _authorizationService.RequireAdministrator("update_event_status");
            var evt = await _eventService.GetByIdAsync(eventId)
                ?? throw new KeyNotFoundException("Event not found.");
            evt.Status = status;
            evt.IsPublished = isPublished;
            evt.UpdatedBy = _userContext.UserName;
            await _eventService.UpdateAsync(evt);
            await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", evt.Name, status.ToString());
            return evt;
        }

        [McpServerTool(Name = "get_eligible_participants_for_event")]
        [Description("Gets all participants eligible to register/participate in an event.")]
        public async Task<IEnumerable<McpParticipantResponse>> GetEligibleParticipantsAsync(Guid eventId)
        {
            return (await _eventService.GetEligibleParticipantsAsync(eventId))
                .Select(participant => participant.ToMcpResponse())
                .ToList();
        }

        [McpServerTool(Name = "add_participant_to_event")]
        [Description("Registers/assigns a participant to an event. Actions taken on behalf of authenticated user.")]
        public async Task<McpResultResponse> AddParticipantToEventAsync(Guid eventId, Guid participantId)
        {
            var participant = await _participantService.GetByIdAsync(participantId)
                ?? throw new KeyNotFoundException("Participant not found.");
            var evt = await _eventService.GetByIdAsync(eventId)
                ?? throw new KeyNotFoundException("Event not found.");
            if (evt.TournamentId != participant.TournamentId)
            {
                throw new InvalidOperationException("The participant and event must belong to the same tournament.");
            }

            await _authorizationService.RequireHouseManagementAsync(participant.HouseId, "add_participant_to_event");
            return (await _eventService.AddParticipantToEventAsync(eventId, participantId, _userContext.UserName))
                .ToMcpResponse();
        }

        [McpServerTool(Name = "remove_participant_from_event")]
        [Description("Removes a participant from an event.")]
        public async Task<string> RemoveParticipantFromEventAsync(Guid eventId, Guid participantId)
        {
            var participant = await _participantService.GetByIdAsync(participantId)
                ?? throw new KeyNotFoundException("Participant not found.");
            var evt = await _eventService.GetByIdAsync(eventId)
                ?? throw new KeyNotFoundException("Event not found.");
            if (evt.TournamentId != participant.TournamentId)
            {
                throw new InvalidOperationException("The participant and event must belong to the same tournament.");
            }

            await _authorizationService.RequireHouseManagementAsync(participant.HouseId, "remove_participant_from_event");
            await _eventService.RemoveParticipantFromEventAsync(eventId, participantId);
            return $"Participant {participantId} removed from event {eventId}.";
        }
    }
}
