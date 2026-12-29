using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Data;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Lib.Services;

/// <summary>
/// Service for managing and retrieving event results.
/// Results represent participant placements and scores in events.
/// </summary>
public class ResultService : IResultService
{
    private readonly SportsDayDbContext _context;
    private readonly ITournamentService _tournamentService;
    private readonly ILogger<ResultService> _logger;

    public ResultService(
        SportsDayDbContext context,
        ITournamentService tournamentService,
        ILogger<ResultService> logger)
    {
        _context = context;
        _tournamentService = tournamentService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IEnumerable<Models.Result>> GetByTournamentIdAsync(Guid tournamentId)
    {
        try
        {
            return await _context.Results
                .Include(result => result.Event)
                .Include(result => result.Participant)
                .Include(result => result.House)
                .Where(result => result.TournamentId == tournamentId)
                .OrderByDescending(result => result.Event.ScheduledTime)
                .ThenBy(result => result.Event.Name)
                .ThenBy(result => result.Placement)
                .AsNoTracking()
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving results for tournament {TournamentId}", tournamentId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Models.Result?> GetByIdWithDetailsAsync(Guid resultId)
    {
        try
        {
            return await _context.Results
                .Include(result => result.Event)
                .Include(result => result.Participant)
                .Include(result => result.House)
                .AsNoTracking()
                .FirstOrDefaultAsync(result => result.Id == resultId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving result {ResultId}", resultId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Models.Result> CreateResultAsync(Guid eventId, Guid participantId, int? placement,
        decimal? speedOrDistance, string? resultLabel, bool isPublished, string createdBy)
    {
        try
        {
            var evt = await _context.Events.FirstOrDefaultAsync(evt => evt.Id == eventId)
                ?? throw new KeyNotFoundException("Event not found.");
            var participant = await _context.Participants.FirstOrDefaultAsync(participant => participant.Id == participantId)
                ?? throw new KeyNotFoundException("Participant not found.");
            if (participant.TournamentId != evt.TournamentId)
            {
                throw new InvalidOperationException("The participant and event must belong to the same tournament.");
            }
            if (await _context.Results.AnyAsync(result => result.EventId == eventId && result.ParticipantId == participantId))
            {
                throw new InvalidOperationException("Participant is already registered for this event.");
            }

            var result = new Models.Result
            {
                Id = Guid.NewGuid(), 
                EventId = eventId, 
                ParticipantId = participantId, 
                HouseId = participant.HouseId,
                TournamentId = evt.TournamentId, Placement = placement, 
                SpeedOrDistance = speedOrDistance,
                ResultLabel = string.IsNullOrWhiteSpace(resultLabel) ? null : resultLabel.ToUpperInvariant(), 
                IsPublished = isPublished,
                CreatedAt = DateTime.Now, CreatedBy = createdBy
            };
            if (result.ResultLabel != null)
            {
                result.IsDisqualified = result.ResultLabel == "DQ";
            }
            else
            {
                result.Points = CalculatePoints(evt.PointSystem, placement);
            }
            _context.Results.Add(result);
            await _context.SaveChangesAsync();
            return await LoadResultAsync(result.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating result for event {EventId} and participant {ParticipantId}", eventId, participantId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task DeleteResultAsync(Guid resultId)
    {
        try
        {
            var result = await _context.Results.FindAsync(resultId) ?? throw new KeyNotFoundException("Result not found.");
            _context.Results.Remove(result);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting result {ResultId}", resultId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task SetEventResultsPublicationAsync(Guid eventId, bool isPublished, string updatedBy)
    {
        try
        {
            var evt = await _context.Events.FindAsync(eventId) ?? throw new KeyNotFoundException("Event not found.");
            var results = await _context.Results
                .Where(result => result.EventId == eventId
                    && (result.Placement.HasValue || result.SpeedOrDistance.HasValue || result.ResultLabel != null))
                .ToListAsync();
            foreach (var result in results)
            {
                result.IsPublished = isPublished;
                result.UpdatedAt = DateTime.Now;
                result.UpdatedBy = updatedBy;
            }
            evt.IsPublished = isPublished;
            evt.Status = isPublished ? EventStatus.Scored : EventStatus.Completed;
            evt.UpdatedAt = DateTime.Now;
            evt.UpdatedBy = updatedBy;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting publication for results in event {EventId}", eventId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyCollection<Models.Result>> UpdateEventResultsAsync(
        Guid eventId,
        IEnumerable<ResultUpdateRequest> results,
        string updatedBy)
    {
        try
        {
            var evt = await _context.Events
                .Include(e => e.Results)
                    .ThenInclude(r => r.Participant)
                .FirstOrDefaultAsync(e => e.Id == eventId)
                ?? throw new KeyNotFoundException("Event not found.");

            var updates = results
                .Where(result => result.ResultId != Guid.Empty)
                .ToDictionary(result => result.ResultId);

            if (updates.Keys.Any(resultId => evt.Results.All(result => result.Id != resultId)))
            {
                throw new InvalidOperationException("A result does not belong to the specified event.");
            }

            foreach (var result in evt.Results.Where(result => updates.ContainsKey(result.Id)))
            {
                var update = updates[result.Id];
                result.ResultLabel = string.IsNullOrWhiteSpace(update.ResultLabel) ? null : update.ResultLabel;

                if (result.ResultLabel != null)
                {
                    result.Points = 0;
                    result.Placement = null;
                    //result.SpeedOrDistance = null; // keep measurement even if DQ
                    result.IsNewRecord = false;
                    result.IsDisqualified = result.ResultLabel == "DQ";
                }
                else
                {
                    result.IsDisqualified = false;
                    result.Placement = update.Placement;
                    result.SpeedOrDistance = update.SpeedOrDistance;
                    result.Points = update.SpeedOrDistance.HasValue
                        ? 0
                        : CalculatePoints(evt.PointSystem, update.Placement);
                }

                result.UpdatedAt = DateTime.Now;
                result.UpdatedBy = updatedBy;
            }

            var measuredResults = evt.Results
                .Where(result => result.SpeedOrDistance.HasValue && !result.IsDisqualified)
                .ToList();
            var rankedResults = evt.Type == EventType.Speed
                ? measuredResults.OrderBy(result => result.SpeedOrDistance).ToList()
                : measuredResults.OrderByDescending(result => result.SpeedOrDistance).ToList();

            for (var index = 0; index < rankedResults.Count; index++)
            {
                var result = rankedResults[index];
                result.Placement = index + 1;
                result.Points = CalculatePoints(evt.PointSystem, result.Placement);

                UpdateRecord(evt, result);
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Results for event {EventId} updated by {UpdatedBy}", eventId, updatedBy);
            return evt.Results.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating results for event {EventId}", eventId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<Models.Result> UpdateResultAsync(
        Guid resultId,
        Guid participantId,
        int houseId,
        int? placement,
        decimal? speedOrDistance,
        string? resultLabel,
        bool isPublished,
        string updatedBy)
    {
        try
        {
            var result = await _context.Results
                .Include(r => r.Event)
                .Include(r => r.Participant)
                .FirstOrDefaultAsync(r => r.Id == resultId)
                ?? throw new KeyNotFoundException("Result not found.");

            var participant = await _context.Participants.FindAsync(participantId)
                ?? throw new KeyNotFoundException("Participant not found.");

            if (participant.HouseId != houseId || participant.TournamentId != result.TournamentId)
            {
                throw new InvalidOperationException("The participant must belong to the specified house and tournament.");
            }

            result.ParticipantId = participantId;
            result.Participant = participant;
            result.HouseId = houseId;
            result.IsPublished = isPublished;
            result.ResultLabel = string.IsNullOrWhiteSpace(resultLabel) ? null : resultLabel;

            if (result.ResultLabel != null)
            {
                result.Points = 0;
                result.Placement = null;
                //result.SpeedOrDistance = null; //keep even if
                result.IsNewRecord = false;
                result.IsDisqualified = result.ResultLabel == "DQ";
            }
            else
            {
                result.Placement = placement;
                result.SpeedOrDistance = speedOrDistance;
                result.IsDisqualified = false;
                result.Points = CalculatePoints(result.Event.PointSystem, placement);
            }

            result.UpdatedAt = DateTime.Now;
            result.UpdatedBy = updatedBy;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Result {ResultId} updated by {UpdatedBy}", resultId, updatedBy);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating result {ResultId}", resultId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ResultsIndexViewModel> GetResultsIndexAsync(
        DivisionType? division = null,
        EventClass? eventClass = null,
        string? category = null,
        int? houseId = null,
        Guid? eventId = null)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            
            var results = await GetFilteredResultsAsync(division, eventClass, category, houseId, eventId);
            var categories = await GetCategoriesWithResultsAsync();
            var houses = await GetHousesWithResultsAsync();
            var events = await GetEventsWithResultsAsync();
            var houseStandings = activeTournament == null
                ? Enumerable.Empty<HouseStandingViewModel>()
                : await GetHouseStandingsAsync(activeTournament.Id);
            var scoredEventCount = activeTournament == null
                ? 0
                : await _context.Events.CountAsync(evt =>
                    evt.TournamentId == activeTournament.Id && evt.Status == EventStatus.Scored);
            var completedEventCount = activeTournament == null
                ? 0
                : await _context.Events.CountAsync(evt =>
                    evt.TournamentId == activeTournament.Id
                    && (evt.Status == EventStatus.Completed || evt.Status == EventStatus.Scored));

            return new ResultsIndexViewModel
            {
                Results = results.ToList(),
                HouseStandings = houseStandings,
                Categories = categories,
                Houses = houses,
                Events = events,
                SelectedDivision = division,
                SelectedClass = eventClass,
                SelectedCategory = category,
                SelectedHouseId = houseId,
                SelectedEventId = eventId,
                ActiveTournamentName = activeTournament?.Name,
                ScoredEventCount = scoredEventCount,
                CompletedEventCount = completedEventCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting results index");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ResultViewModel>> GetAllResultsAsync()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                _logger.LogWarning("No active tournament found when loading results");
                return Enumerable.Empty<ResultViewModel>();
            }

            var results = await _context.Results
                .Include(r => r.Event)
                .Include(r => r.Participant)
                .Include(r => r.House)
                .Include(r => r.Tournament)
                .Where(r => r.TournamentId == activeTournament.Id && r.Placement.HasValue)
                .OrderByDescending(r => r.CreatedAt)
                .AsNoTracking()
                .ToListAsync();

            return results.Select(MapToViewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving all results");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ResultViewModel>> GetResultsByDivisionAsync(DivisionType division)
    {
        try
        {
            var allResults = await GetAllResultsAsync();
            return allResults.Where(r => r.Division == division);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving results for division {Division}", division);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ResultViewModel>> GetResultsByHouseAsync(int houseId)
    {
        try
        {
            var allResults = await GetAllResultsAsync();
            return allResults.Where(r => r.HouseId == houseId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving results for house {HouseId}", houseId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ResultViewModel>> GetResultsByEventAsync(Guid eventId)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                _logger.LogWarning("No active tournament found when loading results by event");
                return Enumerable.Empty<ResultViewModel>();
            }

            var results = await _context.Results
                .Include(r => r.Event)
                .Include(r => r.Participant)
                .Include(r => r.House)
                .Include(r => r.Tournament)
                .Where(r => r.TournamentId == activeTournament.Id && r.EventId == eventId && r.Placement.HasValue)
                .OrderBy(r => r.Placement)
                .AsNoTracking()
                .ToListAsync();

            return results.Select(MapToViewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving results for event {EventId}", eventId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ResultViewModel?> GetResultByIdAsync(Guid resultId)
    {
        try
        {
            var result = await _context.Results
                .Include(r => r.Event)
                .Include(r => r.Participant)
                .Include(r => r.House)
                .Include(r => r.Tournament)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == resultId);

            if (result == null)
            {
                return null;
            }

            return MapToViewModel(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving result {ResultId}", resultId);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<string>> GetCategoriesWithResultsAsync()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                return Enumerable.Empty<string>();
            }

            var categories = await _context.Events
                .AsNoTracking()
                .Where(e => e.TournamentId == activeTournament.Id)
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return categories;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving categories with results");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<(int Id, string Name)>> GetHousesWithResultsAsync()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                return Enumerable.Empty<(int, string)>();
            }

            var houses = await _context.Houses
                .AsNoTracking()
                .Select(h => new { h.Id, h.Name })
                .OrderBy(h => h.Name)
                .ToListAsync();

            return houses.Select(h => (h.Id, h.Name));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving houses with results");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<(Guid Id, string Name)>> GetEventsWithResultsAsync()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                return Enumerable.Empty<(Guid, string)>();
            }

            var events = await _context.Events
                .AsNoTracking()
                .Where(e => e.TournamentId == activeTournament.Id)
                .Select(e => new { e.Id, e.Name })
                .OrderBy(e => e.Name)
                .ToListAsync();

            return events.Select(e => (e.Id, e.Name));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving events with results");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ResultViewModel>> GetTopResultsAsync(int count = 10)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                _logger.LogWarning("No active tournament found when loading top results");
                return Enumerable.Empty<ResultViewModel>();
            }

            var results = await _context.Results
                .Include(r => r.Event)
                .Include(r => r.Participant)
                .Include(r => r.House)
                .Include(r => r.Tournament)
                .Where(r => r.TournamentId == activeTournament.Id && r.Placement.HasValue && r.Placement <= 3)
                .OrderBy(r => r.Placement)
                .ThenByDescending(r => r.Points)
                .ThenByDescending(r => r.CreatedAt)
                .Take(count)
                .AsNoTracking()
                .ToListAsync();

            return results.Select(MapToViewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving top results");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<ResultStatisticsViewModel> GetResultStatisticsAsync()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                return new ResultStatisticsViewModel();
            }

            var results = await _context.Results
                .Include(r => r.Event)
                .Include(r => r.House)
                .Where(r => r.TournamentId == activeTournament.Id && r.Placement.HasValue)
                .AsNoTracking()
                .ToListAsync();

            var resultsByDivision = results
                .GroupBy(r => r.Event.GenderGroup)
                .ToDictionary(g => g.Key, g => g.Count());

            var pointsByHouse = results
                .GroupBy(r => r.House.Name)
                .ToDictionary(g => g.Key, g => g.Sum(r => r.Points));

            return new ResultStatisticsViewModel
            {
                TotalResults = results.Count,
                EventsWithResults = results.Select(r => r.EventId).Distinct().Count(),
                ParticipantsWithResults = results.Select(r => r.ParticipantId).Distinct().Count(),
                NewRecordsSet = results.Count(r => r.IsNewRecord),
                TotalPointsAwarded = results.Sum(r => r.Points),
                ResultsByDivision = resultsByDivision,
                PointsByHouse = pointsByHouse,
                ActiveTournamentName = activeTournament.Name
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving result statistics");
            throw;
        }
    }

    /// <summary>
    /// Gets filtered results based on the provided criteria.
    /// </summary>
    private async Task<IEnumerable<ResultViewModel>> GetFilteredResultsAsync(
        DivisionType? division,
        EventClass? eventClass,
        string? category,
        int? houseId,
        Guid? eventId)
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            return Enumerable.Empty<ResultViewModel>();
        }

        var query = _context.Results
            .Include(r => r.Event)
            .Include(r => r.Participant)
            .Include(r => r.House)
            .Include(r => r.Tournament)
            .Where(r => r.TournamentId == activeTournament.Id && r.Placement.HasValue)
            .AsNoTracking();

        if (division.HasValue)
        {
            query = query.Where(r => r.Event.GenderGroup == division.Value);
        }

        if (eventClass.HasValue)
        {
            query = query.Where(r => r.Event.ClassGroupNumber == (int)eventClass.Value);
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(r => r.Event.Category == category);
        }

        if (houseId.HasValue)
        {
            query = query.Where(r => r.HouseId == houseId.Value);
        }

        if (eventId.HasValue)
        {
            query = query.Where(r => r.EventId == eventId.Value);
        }

        var results = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return results.Select(MapToViewModel);
    }

    /// <summary>
    /// Gets the active tournament's overall and division house standings.
    /// </summary>
    private async Task<IEnumerable<HouseStandingViewModel>> GetHouseStandingsAsync(Guid tournamentId)
    {
        var houses = await _context.Houses
            .AsNoTracking()
            .OrderBy(house => house.Name)
            .Select(house => new { house.Id, house.Name, house.Color })
            .ToListAsync();

        var pointsByHouseAndDivision = await _context.Results
            .Where(result => result.TournamentId == tournamentId && result.Placement.HasValue)
            .GroupBy(result => new { result.HouseId, result.Event.GenderGroup })
            .Select(group => new
            {
                group.Key.HouseId,
                Division = group.Key.GenderGroup,
                Points = group.Sum(result => result.Points)
            })
            .AsNoTracking()
            .ToListAsync();

        var standings = houses
            .Select(house => new HouseStandingViewModel
            {
                House = new ResultHouseModel()
                {
                    Color = house.Color,
                    Name = house.Name
                },
                HouseId = house.Id,
                HouseName = house.Name,
                BoysPoints = pointsByHouseAndDivision
                    .Where(points => points.HouseId == house.Id && points.Division == DivisionType.Boys)
                    .Sum(points => points.Points),
                GirlsPoints = pointsByHouseAndDivision
                    .Where(points => points.HouseId == house.Id && points.Division == DivisionType.Girls)
                    .Sum(points => points.Points),
                OpenPoints = pointsByHouseAndDivision
                    .Where(points => points.HouseId == house.Id && points.Division == DivisionType.Open)
                    .Sum(points => points.Points)
            })
            .Select(standing =>
            {
                standing.TotalPoints = standing.BoysPoints + standing.GirlsPoints + standing.OpenPoints;
                return standing;
            })
            .OrderByDescending(standing => standing.TotalPoints)
            .ThenBy(standing => standing.HouseName)
            .ToList();

        if (!standings.Any(standing => standing.TotalPoints != 0))
        {
            return standings;
        }

        var rank = 0;
        var previousPoints = int.MinValue;
        for (var index = 0; index < standings.Count; index++)
        {
            if (standings[index].TotalPoints != previousPoints)
            {
                rank = index + 1;
                previousPoints = standings[index].TotalPoints;
            }

            standings[index].Rank = rank;
        }

        return standings;
    }

    /// <summary>
    /// Maps a Result entity to a ResultViewModel.
    /// </summary>
    private static ResultViewModel MapToViewModel(Models.Result result)
    {
        return new ResultViewModel
        {
            ResultId = result.Id,
            EventId = result.EventId,
            EventName = result.Event.Name,
            EventNumber = result.Event.EventNumber,
            ParticipantId = result.ParticipantId,
            ParticipantName = $"{result.Participant.FirstName} {result.Participant.LastName}",
            Division = result.Event.GenderGroup,
            ClassGroupNumber = result.Event.ClassGroupNumber,
            Category = result.Event.Category,
            EventType = result.Event.Type,
            Placement = result.Placement,
            SpeedOrDistance = result.SpeedOrDistance,
            Points = result.Points,
            IsNewRecord = result.IsNewRecord,
            IsDisqualified = result.IsDisqualified,
            IsPublished = result.IsPublished,
            ResultLabel = result.ResultLabel,
            HouseId = result.HouseId,
            HouseName = result.House.Name,
            HouseColor = result.House.Color,
            TournamentId = result.TournamentId,
            TournamentName = result.Tournament.Name,
            RecordedAt = result.CreatedAt
        };
    }

    private async Task<Models.Result> LoadResultAsync(Guid resultId)
    {
        return await _context.Results
            .Include(result => result.Event)
            .Include(result => result.Participant)
            .Include(result => result.House)
            .FirstOrDefaultAsync(result => result.Id == resultId)
            ?? throw new KeyNotFoundException("Result not found after creation.");
    }

    private static int CalculatePoints(string pointSystem, int? placement)
    {
        if (!placement.HasValue)
        {
            return 0;
        }

        var points = pointSystem.Split(',').Select(int.Parse).ToList();
        return placement.Value <= points.Count ? points[placement.Value - 1] : 0;
    }

    private static void UpdateRecord(Models.Event evt, Models.Result result)
    {
        if (!result.SpeedOrDistance.HasValue)
        {
            return;
        }

        var isRecord = !evt.Record.HasValue
            || (evt.Type == EventType.Speed && result.SpeedOrDistance < evt.Record)
            || (evt.Type == EventType.Distance && result.SpeedOrDistance > evt.Record);

        if (!isRecord)
        {
            return;
        }

        result.IsNewRecord = true;
        //evt.Record = result.SpeedOrDistance;
        //evt.RecordHolder = result.Participant?.FullName;
        //DO NOT change Event data; Event data holds info coming in
    }
}
