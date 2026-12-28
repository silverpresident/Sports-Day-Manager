using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class ParticipantMcpTools
    {
        private readonly IParticipantService _participantService;
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;

        public ParticipantMcpTools(
            IParticipantService participantService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _participantService = participantService;
            _userContext = userContext;
            _authorizationService = authorizationService;
        }

        [McpServerTool(Name = "list_all_participants")]
        [Description("Lists all participants across the system.")]
        public async Task<IEnumerable<McpParticipantResponse>> ListAllParticipantsAsync()
        {
            return (await _participantService.GetAllAsync()).Select(participant => participant.ToMcpResponse()).ToList();
        }

        [McpServerTool(Name = "get_participants_by_house")]
        [Description("Gets all participants belonging to a specific house.")]
        public async Task<IEnumerable<McpParticipantResponse>> GetParticipantsByHouseAsync(int houseId)
        {
            return (await _participantService.GetByHouseIdAsync(houseId)).Select(participant => participant.ToMcpResponse()).ToList();
        }

        [McpServerTool(Name = "get_participant_by_id")]
        [Description("Gets participant details by ID.")]
        public async Task<McpParticipantResponse?> GetParticipantByIdAsync(Guid participantId)
        {
            var participant = await _participantService.GetByIdAsync(participantId);
            return participant?.ToMcpResponse();
        }

        [McpServerTool(Name = "create_participant")]
        [Description("Registers a new participant. Its age and class group are assigned automatically from date of birth and the tournament age date. Action performed on behalf of authenticated user.")]
        public async Task<McpParticipantResponse> CreateParticipantAsync(
            Guid tournamentId,
            int houseId,
            string firstName,
            string lastName,
            DateTime dateOfBirth,
            DivisionType genderGroup)
        {
            await _authorizationService.RequireHouseManagementAsync(houseId, "create_participant");

            var participant = new Participant
            {
                Id = Guid.NewGuid(),
                TournamentId = tournamentId,
                HouseId = houseId,
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = dateOfBirth,
                GenderGroup = genderGroup,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            return (await _participantService.CreateAsync(participant)).ToMcpResponse();
        }

        [McpServerTool(Name = "update_participant")]
        [Description("Updates a participant's personal details. Age and class group are reassigned automatically from date of birth and the tournament age date. Action performed on behalf of authenticated user.")]
        public async Task<McpParticipantResponse> UpdateParticipantAsync(
            Guid participantId,
            string firstName,
            string lastName,
            DateTime dateOfBirth,
            DivisionType genderGroup,
            string? notes = null)
        {
            var participant = await _participantService.GetByIdAsync(participantId)
                ?? throw new KeyNotFoundException("Participant not found.");

            await _authorizationService.RequireHouseManagementAsync(participant.HouseId, "update_participant");

            participant.FirstName = firstName;
            participant.LastName = lastName;
            participant.DateOfBirth = dateOfBirth;
            participant.GenderGroup = genderGroup;
            participant.Notes = notes;
            participant.UpdatedBy = _userContext.UserName;

            await _participantService.UpdateAsync(participant);
            return participant.ToMcpResponse();
        }

        [McpServerTool(Name = "delete_participant")]
        [Description("Deletes a participant by ID.")]
        public async Task<string> DeleteParticipantAsync(Guid participantId)
        {
            var participant = await _participantService.GetByIdAsync(participantId)
                ?? throw new KeyNotFoundException("Participant not found.");
            await _authorizationService.RequireHouseManagementAsync(participant.HouseId, "delete_participant");
            await _participantService.DeleteAsync(participantId);
            return $"Participant {participantId} deleted successfully.";
        }
    }
}
