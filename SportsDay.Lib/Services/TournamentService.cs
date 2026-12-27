using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.Workers;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SportsDay.Lib.Services
{
    public class TournamentService : ITournamentService
    {
        private readonly SportsDayDbContext _context;
        private readonly IParticipantAgeRecalculationQueue _participantAgeRecalculationQueue;
        private readonly ILogger<TournamentService> _logger;

        public TournamentService(
            SportsDayDbContext context,
            IParticipantAgeRecalculationQueue participantAgeRecalculationQueue,
            ILogger<TournamentService> logger)
        {
            _context = context;
            _participantAgeRecalculationQueue = participantAgeRecalculationQueue;
            _logger = logger;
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
            try
            {
                var existingTournament = await _context.Tournaments.FindAsync(tournament.Id)
                    ?? throw new InvalidOperationException($"Tournament {tournament.Id} not found");
                _context.ChangeTracker.DetectChanges();
                var originalAgeDate = _context.Entry(existingTournament).Property(t => t.AgeDate).OriginalValue;
                var ageDateChanged = originalAgeDate.Date != tournament.AgeDate.Date;

                existingTournament.Name = tournament.Name;
                existingTournament.TournamentDate = tournament.TournamentDate;
                existingTournament.AgeDate = tournament.AgeDate;
                existingTournament.IsActive = tournament.IsActive;
                existingTournament.UpdatedAt = tournament.UpdatedAt == default ? DateTime.Now : tournament.UpdatedAt;
                existingTournament.UpdatedBy = string.IsNullOrWhiteSpace(tournament.UpdatedBy)
                    ? existingTournament.UpdatedBy
                    : tournament.UpdatedBy;
                await _context.SaveChangesAsync();

                if (ageDateChanged)
                {
                    await _participantAgeRecalculationQueue.QueueAsync(
                        tournament.Id,
                        tournament.UpdatedBy ?? "System");
                }

                _logger.LogInformation("Tournament {TournamentId} updated; age date changed and recalculation queued: {AgeDateChanged}",
                    tournament.Id, ageDateChanged);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating tournament {TournamentId}", tournament.Id);
                throw;
            }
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
