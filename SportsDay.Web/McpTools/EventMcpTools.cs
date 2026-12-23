using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class EventMcpTools
    {
        private readonly IEventService _eventService;
        private readonly IParticipantService _participantService;
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;

        public EventMcpTools(
            IEventService eventService,
            IParticipantService participantService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _eventService = eventService;
            _participantService = participantService;
            _userContext = userContext;
            _authorizationService = authorizationService;
        }

        [McpServerTool(Name = "list_active_tournament_events")]
        [Description("Lists all events in the active tournament.")]
        public async Task<IEnumerable<Event>> GetEventsInActiveTournamentAsync()
        {
            return await _eventService.GetByActiveTournamentAsync();
        }

        [McpServerTool(Name = "get_event_by_id")]
        [Description("Gets event details by Event ID, including details and results.")]
        public async Task<Event?> GetEventByIdAsync(Guid eventId)
        {
            return await _eventService.GetByIdWithDetailsAsync(eventId);
        }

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
            string? recordHolder = null)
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

        [McpServerTool(Name = "get_eligible_participants_for_event")]
        [Description("Gets all participants eligible to register/participate in an event.")]
        public async Task<IEnumerable<Participant>> GetEligibleParticipantsAsync(Guid eventId)
        {
            return await _eventService.GetEligibleParticipantsAsync(eventId);
        }

        [McpServerTool(Name = "add_participant_to_event")]
        [Description("Registers/assigns a participant to an event. Actions taken on behalf of authenticated user.")]
        public async Task<Result> AddParticipantToEventAsync(Guid eventId, Guid participantId)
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
            return await _eventService.AddParticipantToEventAsync(eventId, participantId, _userContext.UserName);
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
