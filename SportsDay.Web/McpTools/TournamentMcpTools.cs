using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class TournamentMcpTools
    {
        private readonly ITournamentService _tournamentService;
        private readonly McpUserContext _userContext;

        public TournamentMcpTools(ITournamentService tournamentService, McpUserContext userContext)
        {
            _tournamentService = tournamentService;
            _userContext = userContext;
        }

        [McpServerTool(Name = "get_active_tournament")]
        [Description("Gets the currently active tournament details.")]
        public async Task<Tournament?> GetActiveTournamentAsync()
        {
            return await _tournamentService.GetActiveTournamentAsync();
        }

        [McpServerTool(Name = "list_tournaments")]
        [Description("Lists all tournaments in the system.")]
        public async Task<List<Tournament>> ListTournamentsAsync()
        {
            return await _tournamentService.GetTournamentsAsync();
        }

        [McpServerTool(Name = "get_tournament_by_id")]
        [Description("Gets tournament details by tournament ID.")]
        public async Task<Tournament?> GetTournamentByIdAsync(Guid id)
        {
            return await _tournamentService.GetTournamentByIdAsync(id);
        }

        [McpServerTool(Name = "create_tournament")]
        [Description("Creates a new tournament. Requires Administrator role.")]
        public async Task<Tournament> CreateTournamentAsync(string name, DateTime tournamentDate, DateTime? ageDate = null)
        {
            if (!_userContext.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only Administrators can create tournaments.");
            }

            var tournament = new Tournament
            {
                Id = Guid.NewGuid(),
                Name = name,
                TournamentDate = tournamentDate,
                AgeDate = ageDate ?? tournamentDate,
                IsActive = false,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            await _tournamentService.CreateTournamentAsync(tournament);
            return tournament;
        }

        [McpServerTool(Name = "set_active_tournament")]
        [Description("Sets the specified tournament as active. Requires Administrator role.")]
        public async Task<string> SetActiveTournamentAsync(Guid id)
        {
            if (!_userContext.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only Administrators can set the active tournament.");
            }

            await _tournamentService.SetActiveTournamentAsync(id);
            return $"Tournament {id} is now set to active.";
        }
    }
}
