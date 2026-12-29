using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using SportsDay.Lib.Models;
using SportsDay.Web.Hubs;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.Areas.Admin.Controllers;

[Area("Admin")]
//[Authorize(Roles = "Administrator")]
public class ResultsController : AdminBaseController
{
    private readonly ITournamentService _tournamentService;
    private readonly IEventService _eventService;
    private readonly IParticipantService _participantService;
    private readonly IHouseService _houseService;
    private readonly IResultService _resultService;
    private readonly IHubContext<SportsHub> _hubContext;
    private readonly ILogger<ResultsController> _logger;
    private readonly IDashboardService _dashboardService;

    public ResultsController(
        ITournamentService tournamentService,
        IEventService eventService,
        IParticipantService participantService,
        IHouseService houseService,
        IResultService resultService,
        IHubContext<SportsHub> hubContext,
        ILogger<ResultsController> logger,
        IDashboardService dashboardService)
    {
        _tournamentService = tournamentService;
        _eventService = eventService;
        _participantService = participantService;
        _houseService = houseService;
        _resultService = resultService;
        _hubContext = hubContext;
        _logger = logger;
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Error"] = "No active tournament found. Please activate a tournament first.";
            return RedirectToAction("Index", "Tournaments", new { area = "Admin" });
        }

        var results = await _resultService.GetByTournamentIdAsync(activeTournament.Id);

        ViewBag.ActiveTournament = activeTournament;
        return View(results);
    }

    public async Task<IActionResult> Create()
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                TempData["Error"] = "No active tournament found. Please activate a tournament first.";
                return RedirectToAction("Index", "Tournaments", new { area = "Admin" });
            }

            await PopulateViewBagAsync(activeTournament.Id);
            var hasEvents = (await _eventService.GetByTournamentIdAsync(activeTournament.Id)).Any();
            if (!hasEvents)
            {
                TempData["Info"] = "Create and start an event before recording results.";
                return RedirectToAction(nameof(Index));
            }

            return View(new Result { TournamentId = activeTournament.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading result entry");
            TempData["Error"] = "Unable to load result entry. Please try again.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Result result)
    {
        if (ModelState.IsValid)
        {
            var createdResult = await _resultService.CreateResultAsync(
                result.EventId, result.ParticipantId, result.Placement, result.SpeedOrDistance,
                result.ResultLabel, result.IsPublished, User.Identity?.Name ?? "system");
            _dashboardService.InvalidateCache();

            // Send real-time updates
            var resultDisplay = !string.IsNullOrEmpty(createdResult.ResultLabel)
                ? createdResult.ResultLabel
                : (createdResult.Placement?.ToString() ?? createdResult.SpeedOrDistance?.ToString());
            
            await _hubContext.Clients.All.SendAsync("ReceiveResult", createdResult.Event.Name,
                createdResult.Participant?.FullName,
                resultDisplay);

            TempData["Success"] = "Result recorded successfully.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateViewBagAsync(result.TournamentId);
        return View(result);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var result = await _resultService.GetByIdWithDetailsAsync(id);

        if (result == null)
        {
            return NotFound();
        }

        await PopulateViewBagAsync(result.TournamentId);
        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, Result result)
    {
        if (id != result.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                var updatedResult = await _resultService.UpdateResultAsync(
                    id, result.ParticipantId, result.HouseId, result.Placement, result.SpeedOrDistance,
                    result.ResultLabel, result.IsPublished, User.Identity?.Name ?? "system");
                _dashboardService.InvalidateCache();

                // Send real-time update
                var resultDisplay = !string.IsNullOrEmpty(updatedResult.ResultLabel)
                    ? updatedResult.ResultLabel
                    : (updatedResult.Placement?.ToString() ?? updatedResult.SpeedOrDistance?.ToString());
                
                await _hubContext.Clients.All.SendAsync("ReceiveResult", updatedResult.Event.Name,
                    updatedResult.Participant?.FullName,
                    resultDisplay);

                TempData["Success"] = "Result updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        await PopulateViewBagAsync(result.TournamentId);
        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _resultService.DeleteResultAsync(id);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        _dashboardService.InvalidateCache();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateViewBagAsync(Guid tournamentId)
    {
        // Get events for active tournament
        var events = (await _eventService.GetByTournamentIdAsync(tournamentId))
            .Where(e => e.Status == EventStatus.InProgress)
            .OrderBy(e => e.GenderGroup)
            .ThenBy(e => e.Name)
            .ToList();

        ViewBag.Events = new SelectList(events, "Id", "Name");

        // Get participants
        var participants = (await _participantService.GetByTournamentIdAsync(tournamentId))
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ToList();

        ViewBag.Participants = new SelectList(participants, "Id", "FullName", null, "House.Name");

        // Get houses
        var houses = await _houseService.GetAllAsync();

        ViewBag.Houses = new SelectList(houses, "Id", "Name");
    }
}
