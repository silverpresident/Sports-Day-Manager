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

        public ParticipantMcpTools(IParticipantService participantService, McpUserContext userContext)
        {
            _participantService = participantService;
            _userContext = userContext;
        }

        [McpServerTool(Name = "list_all_participants")]
        [Description("Lists all participants across the system.")]
        public async Task<IEnumerable<Participant>> ListAllParticipantsAsync()
        {
            return await _participantService.GetAllAsync();
        }

        [McpServerTool(Name = "get_participants_by_house")]
        [Description("Gets all participants belonging to a specific house.")]
        public async Task<IEnumerable<Participant>> GetParticipantsByHouseAsync(int houseId)
        {
            return await _participantService.GetByHouseIdAsync(houseId);
        }

        [McpServerTool(Name = "get_participant_by_id")]
        [Description("Gets participant details by ID.")]
        public async Task<Participant?> GetParticipantByIdAsync(Guid participantId)
        {
            return await _participantService.GetByIdAsync(participantId);
        }

        [McpServerTool(Name = "create_participant")]
        [Description("Registers/creates a new participant. Action performed on behalf of authenticated user.")]
        public async Task<Participant> CreateParticipantAsync(
            Guid tournamentId,
            int houseId,
            string firstName,
            string lastName,
            DateTime dateOfBirth,
            DivisionType genderGroup,
            int classGroupNumber = 1)
        {
            var participant = new Participant
            {
                Id = Guid.NewGuid(),
                TournamentId = tournamentId,
                HouseId = houseId,
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = dateOfBirth,
                GenderGroup = genderGroup,
                ClassGroupNumber = classGroupNumber,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            return await _participantService.CreateAsync(participant);
        }

        [McpServerTool(Name = "delete_participant")]
        [Description("Deletes a participant by ID.")]
        public async Task<string> DeleteParticipantAsync(Guid participantId)
        {
            await _participantService.DeleteAsync(participantId);
            return $"Participant {participantId} deleted successfully.";
        }
    }
}
