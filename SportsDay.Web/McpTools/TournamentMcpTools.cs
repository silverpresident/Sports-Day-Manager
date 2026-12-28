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
        private readonly McpAuthorizationService _authorizationService;

        public TournamentMcpTools(
            ITournamentService tournamentService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _tournamentService = tournamentService;
            _userContext = userContext;
            _authorizationService = authorizationService;
        }

        [McpServerTool(Name = "get_active_tournament")]
        [Description("Gets the details of the currently active tournament without related entities. Use get_tournament_by_id for full details.")]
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
        public async Task<McpTournamentResponse?> GetTournamentByIdAsync(Guid id)
        {
            var tournament = await _tournamentService.GetTournamentByIdAsync(id);
            return tournament?.ToMcpResponse();
        }

        [McpServerTool(Name = "create_tournament")]
        [Description("Creates a new tournament. Requires Administrator role.")]
        public async Task<Tournament> CreateTournamentAsync(string name, DateTime tournamentDate, DateTime? ageDate = null)
        {
            _authorizationService.RequireAdministrator("create_tournament");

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

        [McpServerTool(Name = "update_tournament")]
        [Description("Updates a tournament's name, tournament date, and optional age calculation date. Requires Administrator role.")]
        public async Task<Tournament> UpdateTournamentAsync(
            Guid tournamentId,
            string name,
            DateTime tournamentDate,
            DateTime? ageDate = null)
        {
            _authorizationService.RequireAdministrator("update_tournament");

            var tournament = await _tournamentService.GetTournamentByIdAsync(tournamentId)
                ?? throw new KeyNotFoundException("Tournament not found.");

            tournament.Name = name;
            tournament.TournamentDate = tournamentDate;
            tournament.AgeDate = ageDate ?? tournament.AgeDate;
            tournament.UpdatedBy = _userContext.UserName;
            tournament.UpdatedAt = DateTime.Now;

            await _tournamentService.UpdateTournamentAsync(tournament);
            return tournament;
        }

        [McpServerTool(Name = "set_active_tournament")]
        [Description("Sets the specified tournament as active. Requires Administrator role.")]
        public async Task<string> SetActiveTournamentAsync(Guid id)
        {
            _authorizationService.RequireAdministrator("set_active_tournament");

            await _tournamentService.SetActiveTournamentAsync(id);
            return $"Tournament {id} is now set to active.";
        }
    }
}
