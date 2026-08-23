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
        private readonly McpUserContext _userContext;

        public EventMcpTools(IEventService eventService, McpUserContext userContext)
        {
            _eventService = eventService;
            _userContext = userContext;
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
            if (!_userContext.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only Administrators can create events.");
            }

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
            return await _eventService.AddParticipantToEventAsync(eventId, participantId, _userContext.UserName);
        }

        [McpServerTool(Name = "remove_participant_from_event")]
        [Description("Removes a participant from an event.")]
        public async Task<string> RemoveParticipantFromEventAsync(Guid eventId, Guid participantId)
        {
            await _eventService.RemoveParticipantFromEventAsync(eventId, participantId);
            return $"Participant {participantId} removed from event {eventId}.";
        }
    }
}
