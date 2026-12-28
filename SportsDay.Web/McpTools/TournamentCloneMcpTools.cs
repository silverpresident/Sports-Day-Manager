using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools;

/// <summary>Provides annual tournament carry-over operations.</summary>
[McpServerToolType]
public class TournamentCloneMcpTools
{
    private readonly ITournamentService _tournamentService;
    private readonly IEventService _eventService;
    private readonly IParticipantService _participantService;
    private readonly McpUserContext _userContext;
    private readonly McpAuthorizationService _authorizationService;

    /// <summary>Initializes the tournament clone tool set.</summary>
    public TournamentCloneMcpTools(ITournamentService tournamentService, IEventService eventService,
        IParticipantService participantService, McpUserContext userContext, McpAuthorizationService authorizationService)
    {
        _tournamentService = tournamentService;
        _eventService = eventService;
        _participantService = participantService;
        _userContext = userContext;
        _authorizationService = authorizationService;
    }

    [McpServerTool(Name = "clone_tournament")]
    [Description("Creates a new tournament from a source tournament, optionally carrying over events and participants. Results are never copied. Requires Administrator role.")]
    public async Task<McpTournamentResponse> CloneAsync(Guid sourceTournamentId, string name, DateTime tournamentDate,
        DateTime? ageDate = null, bool includeEvents = true, bool includeParticipants = false)
    {
        _authorizationService.RequireAdministrator("clone_tournament");
        var source = await _tournamentService.GetTournamentByIdAsync(sourceTournamentId)
            ?? throw new KeyNotFoundException("Source tournament not found.");
        var target = new Tournament
        {
            Id = Guid.NewGuid(), Name = name, TournamentDate = tournamentDate, AgeDate = ageDate ?? tournamentDate,
            IsActive = false, CreatedAt = DateTime.Now, CreatedBy = _userContext.UserName
        };
        await _tournamentService.CreateTournamentAsync(target);

        if (includeEvents)
        {
            foreach (var sourceEvent in await _eventService.GetByTournamentIdAsync(source.Id))
            {
                await _eventService.CreateAsync(new Event
                {
                    TournamentId = target.Id, EventNumber = sourceEvent.EventNumber, Name = sourceEvent.Name,
                    GenderGroup = sourceEvent.GenderGroup, ClassGroupNumber = sourceEvent.ClassGroupNumber,
                    AgeGroup = sourceEvent.AgeGroup, ParticipantMaxAge = sourceEvent.ParticipantMaxAge,
                    ParticipantLimit = sourceEvent.ParticipantLimit, MaxParticipantsPerHouse = sourceEvent.MaxParticipantsPerHouse,
                    Category = sourceEvent.Category, Type = sourceEvent.Type, Record = sourceEvent.Record,
                    RecordHolder = sourceEvent.RecordHolder, PointSystem = sourceEvent.PointSystem,
                    ScheduledTime = sourceEvent.ScheduledTime, Status = sourceEvent.Status, IsPublished = false,
                    CreatedBy = _userContext.UserName
                });
            }
        }
        if (includeParticipants)
        {
            foreach (var sourceParticipant in await _participantService.GetByTournamentIdAsync(source.Id))
            {
                await _participantService.CreateAsync(new Participant
                {
                    TournamentId = target.Id, HouseId = sourceParticipant.HouseId, FirstName = sourceParticipant.FirstName,
                    LastName = sourceParticipant.LastName, DateOfBirth = sourceParticipant.DateOfBirth,
                    GenderGroup = sourceParticipant.GenderGroup, Notes = sourceParticipant.Notes, CreatedBy = _userContext.UserName
                });
            }
        }
        return target.ToMcpResponse();
    }
}
