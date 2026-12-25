using Microsoft.EntityFrameworkCore;
using SportsDay.Lib.Data;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SportsDay.Lib.Services
{
    public class TournamentService : ITournamentService
    {
        private readonly SportsDayDbContext _context;

        public TournamentService(SportsDayDbContext context)
        {
            _context = context;
        }

        public async Task<List<Tournament>> GetTournamentsAsync()
        {
            return await _context.Tournaments.AsNoTracking().ToListAsync();
        }

        public async Task<Tournament?> GetTournamentByIdAsync(Guid id)
        {
            return await _context.Tournaments.FindAsync(id);
        }

        public async Task CreateTournamentAsync(Tournament tournament)
        {
            if (tournament.IsActive)
            {
                var currentlyActive = await _context.Tournaments.FirstOrDefaultAsync(t => t.IsActive);
                if (currentlyActive != null)
                {
                    currentlyActive.IsActive = false;
                }
            }

            _context.Tournaments.Add(tournament);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateTournamentAsync(Tournament tournament)
        {
            _context.Entry(tournament).State = EntityState.Modified;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteTournamentAsync(Guid id)
        {
            var tournament = await _context.Tournaments.FindAsync(id);
            if (tournament != null)
            {
                _context.Tournaments.Remove(tournament);
                await _context.SaveChangesAsync();
            }
        }

        public async Task SetActiveTournamentAsync(Guid id)
        {
            var tournamentToActivate = await _context.Tournaments.FindAsync(id);
            if (tournamentToActivate != null)
            {
                var currentlyActive = await _context.Tournaments.FirstOrDefaultAsync(t => t.IsActive);
                if (currentlyActive != null)
                {
                    currentlyActive.IsActive = false;
                }
                tournamentToActivate.IsActive = !tournamentToActivate.IsActive;
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeactivateTournamentAsync(Guid id)
        {
            var tournament = await _context.Tournaments.FindAsync(id);
            if (tournament != null && tournament.IsActive)
            {
                tournament.IsActive = false;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Tournament?> GetActiveTournamentAsync()
        {
            return await _context.Tournaments.AsNoTracking().FirstOrDefaultAsync(t => t.IsActive);
        }

        public async Task EmptySummariesAsync(Guid id)
        {
            await _context.TournamentHouseSummaries
                .Where(s => s.TournamentId == id)
                .ExecuteDeleteAsync();
        }

        public async Task AddSummaryAsync(Guid id, DivisionType division, int classGroupNumber, int houseId, int totalPoints, string createdBy)
        {
            await _context.TournamentHouseSummaries.AddAsync(new TournamentHouseSummary
            {
                TournamentId = id,
                Division = division,
                HouseId = houseId,
                Points = totalPoints,
                ClassGroupNumber = classGroupNumber,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                CreatedBy = createdBy,
                UpdatedBy = createdBy
            });
            await _context.SaveChangesAsync();
            return;
        }
    }
}
