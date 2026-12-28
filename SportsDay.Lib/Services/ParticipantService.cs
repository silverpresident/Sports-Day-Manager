using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Lib.Services;

public class ParticipantService : IParticipantService
{
    private readonly SportsDayDbContext _context;
    private readonly IEventClassGroupService _eventClassGroupService;
    private readonly ILogger<ParticipantService> _logger;

    public ParticipantService(
        SportsDayDbContext context,
        IEventClassGroupService eventClassGroupService,
        ILogger<ParticipantService> logger)
    {
        _context = context;
        _eventClassGroupService = eventClassGroupService;
        _logger = logger;
    }

    public async Task<Participant?> GetByIdAsync(Guid id)
    {
        try
        {
            return await _context.Participants
                .Include(p => p.House)
                .Include(p => p.Tournament)
                .Include(p => p.Results)
                    .ThenInclude(result => result.Event)
                .FirstOrDefaultAsync(p => p.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving participant {Id}", id);
            throw;
        }
    }

    public async Task<IEnumerable<Participant>> GetAllAsync()
    {
        try
        {
            return await _context.Participants
                .Include(p => p.House)
                .Include(p => p.Tournament)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all participants");
            throw;
        }
    }

    public async Task<IEnumerable<Participant>> GetByTournamentIdAsync(Guid tournamentId)
    {
        try
        {
            return await _context.Participants
                .Include(p => p.House)
                .Include(p => p.Tournament)
                .Where(p => p.TournamentId == tournamentId)
                .OrderBy(p => p.House!.Name)
                .ThenBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving participants for tournament {TournamentId}", tournamentId);
            throw;
        }
    }

    public async Task<IEnumerable<Participant>> GetByHouseIdAsync(int houseId)
    {
        try
        {
            return await _context.Participants
                .Include(p => p.House)
                .Include(p => p.Tournament)
                .Where(p => p.HouseId == houseId)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving participants for house {HouseId}", houseId);
            throw;
        }
    }

    public async Task<IEnumerable<Participant>> GetByTournamentAndHouseAsync(Guid tournamentId, int houseId)
    {
        try
        {
            return await _context.Participants
                .Include(p => p.House)
                .Include(p => p.Tournament)
                .Include(p => p.Results)
                .Where(p => p.TournamentId == tournamentId && p.HouseId == houseId)
                .OrderBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving participants for tournament {TournamentId} and house {HouseId}", 
                tournamentId, houseId);
            throw;
        }
    }

    public async Task<Participant> CreateAsync(Participant participant)
    {
        try
        {
            participant.CreatedAt = DateTime.Now;
            
            await AssignAgeClassificationAsync(participant);

            _context.Participants.Add(participant);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Participant {FullName} created for tournament {TournamentId} and house {HouseId} with age {Age} and class group {ClassGroup}",
                participant.FullName, participant.TournamentId, participant.HouseId, participant.AgeInYears, participant.ClassGroupLabel);

            return participant;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating participant {FullName}", participant.FullName);
            throw;
        }
    }

    public async Task UpdateAsync(Participant participant)
    {
        try
        {
            participant.UpdatedAt = DateTime.Now;
            
            await AssignAgeClassificationAsync(participant);

            _context.Participants.Update(participant);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Participant {Id} updated with age {Age} and class group {ClassGroup}",
                participant.Id, participant.AgeInYears, participant.ClassGroupLabel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating participant {Id}", participant.Id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task MoveToHouseAsync(Guid participantId, int houseId, string updatedBy)
    {
        try
        {
            var participant = await _context.Participants.FindAsync(participantId)
                ?? throw new KeyNotFoundException("Participant not found.");
            if (!await _context.Houses.AnyAsync(house => house.Id == houseId))
            {
                throw new KeyNotFoundException("Destination house not found.");
            }
            var registrations = await _context.Results
                .Where(result => result.ParticipantId == participantId && !result.Placement.HasValue
                    && !result.SpeedOrDistance.HasValue && result.ResultLabel == null)
                .ToListAsync();
            participant.HouseId = houseId;
            participant.UpdatedAt = DateTime.Now;
            participant.UpdatedBy = updatedBy;
            foreach (var registration in registrations)
            {
                registration.HouseId = houseId;
                registration.UpdatedAt = DateTime.Now;
                registration.UpdatedBy = updatedBy;
            }
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error moving participant {ParticipantId} to house {HouseId}", participantId, houseId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task RecalculateAgeClassificationsForTournamentAsync(Guid tournamentId, string updatedBy)
    {
        try
        {
            var tournament = await _context.Tournaments.FindAsync(tournamentId)
                ?? throw new InvalidOperationException($"Tournament {tournamentId} not found");
            var participants = await _context.Participants
                .Where(p => p.TournamentId == tournamentId)
                .ToListAsync();

            foreach (var participant in participants)
            {
                await AssignAgeClassificationAsync(participant, tournament.AgeDate);
                participant.UpdatedAt = DateTime.Now;
                participant.UpdatedBy = updatedBy;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Recalculated age and class group for {Count} participants in tournament {TournamentId}",
                participants.Count, tournamentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recalculating participant age and class groups for tournament {TournamentId}", tournamentId);
            throw;
        }
    }

    public async Task DeleteAsync(Guid id)
    {
        try
        {
            var participant = await GetByIdAsync(id);
            if (participant == null)
            {
                throw new InvalidOperationException($"Participant {id} not found");
            }

            _context.Participants.Remove(participant);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Participant {Id} deleted", id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting participant {Id}", id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        try
        {
            return await _context.Participants.AnyAsync(p => p.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if participant {Id} exists", id);
            throw;
        }
    }

    /// <summary>
    /// Calculates the participant's tournament age and assigns its configured age/class group.
    /// </summary>
    private async Task AssignAgeClassificationAsync(Participant participant, DateTime? ageDate = null)
    {
        var tournament = await _context.Tournaments.FindAsync(participant.TournamentId)
            ?? throw new InvalidOperationException($"Tournament {participant.TournamentId} not found");

        participant.AgeInYears = _eventClassGroupService.CalculateAge(participant.DateOfBirth, ageDate ?? tournament.AgeDate);

        var classGroup = await _eventClassGroupService.GetClassGroupByAgeAsync(participant.AgeInYears)
            ?? throw new InvalidOperationException("No class group is configured for participant classification.");

        participant.ClassGroupNumber = classGroup.ClassGroupNumber;
        participant.AgeGroup = classGroup.Name;
    }
}
