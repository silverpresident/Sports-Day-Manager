using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Lib.Services;

public class HouseService : IHouseService
{
    private readonly SportsDayDbContext _context;
    private readonly ITournamentService _tournamentService;
    private readonly ILogger<HouseService> _logger;

    public HouseService(
        SportsDayDbContext context,
        ITournamentService tournamentService,
        ILogger<HouseService> logger)
    {
        _context = context;
        _tournamentService = tournamentService;
        _logger = logger;
    }

    public async Task<House?> GetByIdAsync(int id)
    {
        try
        {
            return await _context.Houses
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house {Id}", id);
            throw;
        }
    }

    public async Task<IEnumerable<House>> GetAllAsync()
    {
        try
        {
            return await _context.Houses
                .AsNoTracking()
                .OrderBy(h => h.Name)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all houses");
            throw;
        }
    }

    public async Task<House?> GetByIdWithParticipantsAsync(int id)
    {
        try
        {
            return await _context.Houses
                .Include(h => h.Participants)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house {Id} with participants", id);
            throw;
        }
    }

    public async Task<House?> GetByIdWithResultsAsync(int id)
    {
        try
        {
            return await _context.Houses
                .Include(h => h.Results)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house {Id} with results", id);
            throw;
        }
    }

    public async Task<House?> GetByIdWithDetailsAsync(int id)
    {
        try
        {
            return await _context.Houses
                .Include(h => h.Participants)
                .Include(h => h.Results)
                    .ThenInclude(r => r.Event)
                .Include(h => h.HouseLeaders)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house {Id} with details", id);
            throw;
        }
    }

    public async Task<House> CreateAsync(House house)
    {
        try
        {
            house.CreatedAt = DateTime.Now;
            house.CreatedBy = house.CreatedBy ?? "system";

            _context.Houses.Add(house);
            await _context.SaveChangesAsync();

            _logger.LogInformation("House {Name} created with ID {Id}", house.Name, house.Id);

            return house;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating house {Name}", house.Name);
            throw;
        }
    }

    public async Task UpdateAsync(House house)
    {
        try
        {
            house.UpdatedAt = DateTime.Now;
            house.UpdatedBy = house.UpdatedBy ?? "system";

            _context.Houses.Update(house);
            await _context.SaveChangesAsync();

            _logger.LogInformation("House {Id} updated", house.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating house {Id}", house.Id);
            throw;
        }
    }

    public async Task DeleteAsync(int id)
    {
        try
        {
            var house = await GetByIdAsync(id);
            if (house == null)
            {
                throw new InvalidOperationException($"House {id} not found");
            }

            var isInUse = await _context.Participants.AnyAsync(participant => participant.HouseId == id)
                || await _context.Results.AnyAsync(result => result.HouseId == id)
                || await _context.HouseLeaders.AnyAsync(leader => leader.HouseId == id)
                || await _context.HouseMessages.AnyAsync(message => message.HouseId == id);
            if (isInUse)
            {
                throw new InvalidOperationException("A house with participants, results, leaders, or messages cannot be deleted.");
            }

            _context.Houses.Remove(house);
            await _context.SaveChangesAsync();

            _logger.LogInformation("House {Id} deleted", id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting house {Id}", id);
            throw;
        }
    }

    public async Task<bool> ExistsAsync(int id)
    {
        try
        {
            return await _context.Houses.AnyAsync(h => h.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if house {Id} exists", id);
            throw;
        }
    }

    public async Task<House?> GetByIdWithLeadersAsync(int id)
    {
        try
        {
            return await _context.Houses
                .Include(h => h.HouseLeaders)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house {Id} with leaders", id);
            throw;
        }
    }

    public async Task<HouseDetailsViewModel?> GetHouseDetailsForActiveTournamentAsync(int id)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            
            var house = await _context.Houses
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);

            if (house == null)
            {
                _logger.LogWarning("House {Id} not found", id);
                return null;
            }

            var leaderData = await (
                from houseLeader in _context.HouseLeaders.AsNoTracking()
                join user in _context.Users.AsNoTracking() on houseLeader.UserId equals user.Id
                join claim in _context.UserClaims.AsNoTracking().Where(claim => claim.ClaimType == UserDisplayName.ClaimType)
                    on user.Id equals claim.UserId into displayNameClaims
                from displayNameClaim in displayNameClaims.DefaultIfEmpty()
                where houseLeader.HouseId == id
                select displayNameClaim == null ? null : displayNameClaim.ClaimValue)
                .ToListAsync();

            var houseLeaders = leaderData
                .Select(displayName => new HouseLeaderViewModel
                {
                    DisplayName = string.IsNullOrWhiteSpace(displayName) ? "House Leader" : displayName
                })
                .ToList();

            // Get results for this house in the active tournament
            var houseResults = activeTournament != null
                ? await _context.Results
                    .Include(r => r.Event)
                    .Include(r => r.Participant)
                    .Where(r => r.HouseId == id && r.TournamentId == activeTournament.Id)
                    .AsNoTracking()
                    .ToListAsync()
                : new List<Result>();

            // Calculate total points
            var totalPoints = houseResults.Sum(r => r.Points);

            // Get all house rankings for the active tournament
            var allHouseRankings = await GetAllHouseRankingsForActiveTournamentAsync();
            var overallRank = allHouseRankings.FirstOrDefault(r => r.HouseId == id)?.Rank ?? 0;

            // Build event results
            var eventResults = houseResults
                .GroupBy(r => r.EventId)
                .Select(g => {
                    var firstResult = g.First();
                    var bestResult = g.OrderBy(r => r.Placement).First();
                    return new HouseEventResultViewModel
                    {
                        EventId = firstResult.EventId,
                        EventName = firstResult.Event?.Name ?? "Unknown",
                        EventNumber = firstResult.Event?.EventNumber ?? 0,
                        Division = firstResult.Event?.GenderGroup ?? DivisionType.Open,
                        ClassGroupNumber = firstResult.Event?.ClassGroupNumber ?? (int)EventClass.Open,
                        Placement = bestResult.Placement,
                        Points = g.Sum(r => r.Points),
                        ParticipantName = bestResult.Participant?.FullName,
                        IsNewRecord = g.Any(r => r.IsNewRecord)
                    };
                })
                .OrderBy(e => e.EventNumber)
                .ToList();

            // Calculate division summaries
            var divisionSummaries = new List<DivisionSummaryViewModel>();
            foreach (DivisionType division in Enum.GetValues(typeof(DivisionType)))
            {
                var divisionPoints = houseResults
                    .Where(r => r.Event?.GenderGroup == division)
                    .Sum(r => r.Points);

                if (divisionPoints > 0 || activeTournament != null)
                {
                    // Get rankings for this division
                    var divisionRankings = await GetDivisionRankingsAsync(activeTournament?.Id, division);
                    var divisionRank = divisionRankings.FirstOrDefault(r => r.HouseId == id)?.Rank ?? 0;

                    divisionSummaries.Add(new DivisionSummaryViewModel
                    {
                        Division = division,
                        TotalPoints = divisionPoints,
                        Rank = divisionRank,
                        TotalHouses = divisionRankings.Count()
                    });
                }
            }

            return new HouseDetailsViewModel
            {
                House = house,
                ActiveTournament = activeTournament,
                HouseLeaders = houseLeaders,
                TotalPoints = totalPoints,
                OverallRank = overallRank,
                TotalHouses = allHouseRankings.Count(),
                HasStandings = allHouseRankings.Any(ranking => ranking.Rank > 0),
                EventResults = eventResults,
                DivisionSummaries = divisionSummaries,
                AllHouseRankings = allHouseRankings
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house details for house {Id}", id);
            throw;
        }
    }

    public async Task<HouseResultsViewModel?> GetHouseMembersForActiveTournamentAsync(int id)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            
            var house = await _context.Houses
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);

            if (house == null)
            {
                _logger.LogWarning("House {Id} not found", id);
                return null;
            }

            // Get participants for this house in the active tournament
            var participants = activeTournament != null
                ? await _context.Participants
                    .Include(p => p.Results)
                        .ThenInclude(r => r.Event)
                    .Where(p => p.HouseId == id && p.TournamentId == activeTournament.Id)
                    .AsNoTracking()
                    .ToListAsync()
                : new List<Participant>();

            var participantViewModels = participants
                .Select(p => new HouseParticipantResultViewModel
                {
                    ParticipantId = p.Id,
                    ParticipantNumber = p.ParticipantNumber,
                    FullName = p.FullName,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    Division = p.GenderGroup,
                    ClassGroupNumber = p.ClassGroupNumber,
                    AgeGroup = p.AgeGroup,
                    TotalPoints = p.Results.Sum(r => r.Points),
                    EventCount = p.Results.Count,
                    EventResults = p.Results
                        .Select(r => new ParticipantEventResultViewModel
                        {
                            EventId = r.EventId,
                            EventName = r.Event?.Name ?? "Unknown",
                            EventNumber = r.Event?.EventNumber ?? 0,
                            ClassGroupLabel = r.Event?.ClassGroupLabel ?? "Open",
                            Placement = r.Placement,
                            Points = r.Points,
                            IsNewRecord = r.IsNewRecord,
                            SpeedOrDistance = r.SpeedOrDistance
                        })
                        .OrderBy(e => e.EventNumber)
                        .ToList()
                })
                .OrderByDescending(p => p.TotalPoints)
                .ThenBy(p => p.LastName)
                .ThenBy(p => p.FirstName)
                .ToList();

            return new HouseResultsViewModel
            {
                House = house,
                ActiveTournament = activeTournament,
                Participants = participantViewModels,
                TotalParticipants = participantViewModels.Count,
                TotalPoints = participantViewModels.Sum(p => p.TotalPoints)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving house members for house {Id}", id);
            throw;
        }
    }

    public async Task<IEnumerable<HouseRankingViewModel>> GetAllHouseRankingsForActiveTournamentAsync()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            
            var houses = await _context.Houses
                .AsNoTracking()
                .ToListAsync();

            if (activeTournament == null)
            {
                return houses.Select(h => new HouseRankingViewModel
                {
                    HouseId = h.Id,
                    HouseName = h.Name,
                    HouseColor = h.Color,
                    TotalPoints = 0,
                    Rank = 0
                }).ToList();
            }

            var results = await _context.Results
                .Where(r => r.TournamentId == activeTournament.Id)
                .AsNoTracking()
                .ToListAsync();

            if (!results.Any(result => result.Points != 0))
            {
                return houses.Select(h => new HouseRankingViewModel
                {
                    HouseId = h.Id,
                    HouseName = h.Name,
                    HouseColor = h.Color,
                    TotalPoints = 0,
                    Rank = 0
                }).ToList();
            }

            var housePoints = houses.Select(h => new
            {
                House = h,
                TotalPoints = results.Where(r => r.HouseId == h.Id).Sum(r => r.Points)
            })
            .OrderByDescending(hp => hp.TotalPoints)
            .ToList();

            var rankings = new List<HouseRankingViewModel>();
            var currentRank = 1;
            var previousPoints = -1;

            for (int i = 0; i < housePoints.Count; i++)
            {
                var hp = housePoints[i];
                if (hp.TotalPoints != previousPoints)
                {
                    currentRank = i + 1;
                }
                
                rankings.Add(new HouseRankingViewModel
                {
                    HouseId = hp.House.Id,
                    HouseName = hp.House.Name,
                    HouseColor = hp.House.Color,
                    TotalPoints = hp.TotalPoints,
                    Rank = currentRank
                });

                previousPoints = hp.TotalPoints;
            }

            return rankings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all house rankings");
            throw;
        }
    }

    public async Task<IEnumerable<Event>> GetHouseEventsAsync(int houseId)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            
            if (activeTournament == null)
            {
                _logger.LogWarning("No active tournament found");
                return new List<Event>();
            }

            // Get all events where this house has registered participants (has results)
            var events = await _context.Results
                .Where(r => r.HouseId == houseId && r.TournamentId == activeTournament.Id)
                .Select(r => r.Event)
                .Distinct()
                .OrderBy(e => e.EventNumber)
                .AsNoTracking()
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} events for house {HouseId}", events.Count, houseId);
            return events;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving events for house {HouseId}", houseId);
            throw;
        }
    }

    private async Task<IEnumerable<HouseRankingViewModel>> GetDivisionRankingsAsync(Guid? tournamentId, DivisionType division)
    {
        try
        {
            var houses = await _context.Houses
                .AsNoTracking()
                .ToListAsync();

            if (tournamentId == null)
            {
                return houses.Select(h => new HouseRankingViewModel
                {
                    HouseId = h.Id,
                    HouseName = h.Name,
                    HouseColor = h.Color,
                    TotalPoints = 0,
                    Rank = 0
                }).ToList();
            }

            var results = await _context.Results
                .Include(r => r.Event)
                .Where(r => r.TournamentId == tournamentId && r.Event.GenderGroup == division)
                .AsNoTracking()
                .ToListAsync();

            if (!results.Any(result => result.Points != 0))
            {
                return houses.Select(h => new HouseRankingViewModel
                {
                    HouseId = h.Id,
                    HouseName = h.Name,
                    HouseColor = h.Color,
                    TotalPoints = 0,
                    Rank = 0
                }).ToList();
            }

            var housePoints = houses.Select(h => new
            {
                House = h,
                TotalPoints = results.Where(r => r.HouseId == h.Id).Sum(r => r.Points)
            })
            .OrderByDescending(hp => hp.TotalPoints)
            .ToList();

            var rankings = new List<HouseRankingViewModel>();
            var currentRank = 1;
            var previousPoints = -1;

            for (int i = 0; i < housePoints.Count; i++)
            {
                var hp = housePoints[i];
                if (hp.TotalPoints != previousPoints)
                {
                    currentRank = i + 1;
                }
                
                rankings.Add(new HouseRankingViewModel
                {
                    HouseId = hp.House.Id,
                    HouseName = hp.House.Name,
                    HouseColor = hp.House.Color,
                    TotalPoints = hp.TotalPoints,
                    Rank = currentRank
                });

                previousPoints = hp.TotalPoints;
            }

            return rankings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving division rankings for {Division}", division);
            throw;
        }
    }
}
