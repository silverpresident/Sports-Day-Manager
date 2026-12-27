using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SportsDay.Lib.Services.Interfaces
{
    public interface ITournamentService
    {
        Task<List<Tournament>> GetTournamentsAsync();
        Task<Tournament?> GetTournamentByIdAsync(Guid id);
        Task CreateTournamentAsync(Tournament tournament);
        /// <summary>
        /// Updates a tournament and recalculates its participants when the age date changes.
        /// </summary>
        Task UpdateTournamentAsync(Tournament tournament);
        Task DeleteTournamentAsync(Guid id);
        Task SetActiveTournamentAsync(Guid id);
        Task DeactivateTournamentAsync(Guid id);
        Task<Tournament?> GetActiveTournamentAsync();
        Task EmptySummariesAsync(Guid id);
        Task AddSummaryAsync(Guid id, DivisionType division, int classGroupNumber, int houseId, int totalPoints, string createdBy);
    }
}
