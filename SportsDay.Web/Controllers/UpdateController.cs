using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.Controllers;

[AllowAnonymous]
public class UpdateController : Controller
{
    private readonly ILogger<UpdateController> _logger;
    private readonly ITournamentService _tournamentService;
    private readonly IEventUpdateService _eventUpdateService;

    public UpdateController(
        ILogger<UpdateController> logger,
        ITournamentService tournamentService,
        IEventUpdateService eventUpdateService)
    {
        _logger = logger;
        _tournamentService = tournamentService;
        _eventUpdateService = eventUpdateService;
    }

    public async Task<IActionResult> Index()
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            ViewBag.ActiveTournament = null;
            ViewBag.Updates = new List<EventUpdate>();
            return View();
        }

        var updates = await _eventUpdateService.GetByTournamentIdAsync(activeTournament.Id);

        ViewBag.ActiveTournament = activeTournament;
        ViewBag.Updates = updates;

        return View();
    }

    public async Task<IActionResult> GetUpdates()
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            return PartialView("_UpdateStreamPartial", new List<EventUpdate>());
        }

        var updates = await _eventUpdateService.GetByTournamentIdAsync(activeTournament.Id);

        return PartialView("_UpdateStreamPartial", updates);
    }
}
