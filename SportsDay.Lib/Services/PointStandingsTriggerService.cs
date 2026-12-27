using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.Workers;

namespace SportsDay.Lib.Services;

/// <summary>
/// Queues validated point-standings updates without delaying the initiating request.
/// </summary>
public sealed class PointStandingsTriggerService : IPointStandingsTriggerService
{
    private readonly ITournamentService _tournamentService;
    private readonly IHouseService _houseService;
    private readonly IParticipantService _participantService;
    private readonly IEventService _eventService;
    private readonly IPointStandingsUpdateQueue _queue;
    private readonly ILogger<PointStandingsTriggerService> _logger;

    /// <summary>Initializes the service.</summary>
    public PointStandingsTriggerService(
        ITournamentService tournamentService,
        IHouseService houseService,
        IParticipantService participantService,
        IEventService eventService,
        IPointStandingsUpdateQueue queue,
        ILogger<PointStandingsTriggerService> logger)
    {
        _tournamentService = tournamentService;
        _houseService = houseService;
        _participantService = participantService;
        _eventService = eventService;
        _queue = queue;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PointStandingsUpdateQueueResult> QueueActiveTournamentAsync(string updatedBy)
    {
        var tournament = await GetActiveTournamentAsync();
        return await QueueAsync(new PointStandingsUpdateRequest(
            PointStandingsUpdateType.Tournament, tournament.Id, null, null, null, updatedBy));
    }

    /// <inheritdoc />
    public async Task<PointStandingsUpdateQueueResult> QueueActiveTournamentHouseAsync(int houseId, string updatedBy)
    {
        var tournament = await GetActiveTournamentAsync();
        if (!await _houseService.ExistsAsync(houseId))
        {
            throw new KeyNotFoundException("House not found.");
        }

        return await QueueAsync(new PointStandingsUpdateRequest(
            PointStandingsUpdateType.House, tournament.Id, houseId, null, null, updatedBy));
    }

    /// <inheritdoc />
    public async Task<PointStandingsUpdateQueueResult> QueueParticipantAsync(Guid participantId, string updatedBy)
    {
        if (!await _participantService.ExistsAsync(participantId))
        {
            throw new KeyNotFoundException("Participant not found.");
        }

        return await QueueAsync(new PointStandingsUpdateRequest(
            PointStandingsUpdateType.Participant, null, null, participantId, null, updatedBy));
    }

    /// <inheritdoc />
    public async Task<PointStandingsUpdateQueueResult> QueueEventAsync(Guid eventId, string updatedBy)
    {
        if (!await _eventService.ExistsAsync(eventId))
        {
            throw new KeyNotFoundException("Event not found.");
        }

        return await QueueAsync(new PointStandingsUpdateRequest(
            PointStandingsUpdateType.Event, null, null, null, eventId, updatedBy));
    }

    private async Task<PointStandingsUpdateQueueResult> QueueAsync(PointStandingsUpdateRequest request)
    {
        var result = await _queue.QueueAsync(request);
        _logger.LogInformation(
            "Point standings {UpdateType} update {QueueState}",
            request.Type,
            result.IsQueued ? "queued" : "throttled");
        return result;
    }

    private async Task<Models.Tournament> GetActiveTournamentAsync()
    {
        return await _tournamentService.GetActiveTournamentAsync()
            ?? throw new InvalidOperationException("There is no active tournament.");
    }
}
