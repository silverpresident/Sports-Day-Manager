using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SportsDay.Lib.Models;
using SportsDay.Web.Hubs;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Services;

namespace SportsDay.Web.Areas.Admin.Controllers;

[Area("Admin")]
//[Authorize(Roles = "Administrator")]
public class AnnouncementsController : AdminBaseController
{
    private readonly ITournamentService _tournamentService;
    private readonly IAnnouncementService _announcementService;
    private readonly IHubContext<SportsHub> _hubContext;
    private readonly IAnnouncementMarkdownRenderer _markdownRenderer;
    private readonly IDashboardService _dashboardService;
    private readonly ILogger<AnnouncementsController> _logger;

    public AnnouncementsController(
        ITournamentService tournamentService,
        IAnnouncementService announcementService,
        IHubContext<SportsHub> hubContext,
        IAnnouncementMarkdownRenderer markdownRenderer,
        IDashboardService dashboardService,
        ILogger<AnnouncementsController> logger)
    {
        _tournamentService = tournamentService;
        _announcementService = announcementService;
        _hubContext = hubContext;
        _markdownRenderer = markdownRenderer;
        _dashboardService = dashboardService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Error"] = "No active tournament found. Please activate a tournament first.";
            return RedirectToAction("Index", "Tournaments", new { area = "Admin" });
        }

        var announcements = await _announcementService.GetByTournamentIdAsync(activeTournament.Id);

        ViewBag.ActiveTournament = activeTournament;
        return View(announcements);
    }

    public async Task<IActionResult> Create()
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Error"] = "No active tournament found. Please activate a tournament first.";
            return RedirectToAction("Index", "Tournaments", new { area = "Admin" });
        }

        return View(new Announcement 
        { 
            TournamentId = activeTournament.Id,
            Priority = AnnouncementPriority.Info,
            IsEnabled = true,
            CreatedAt = DateTime.Now
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Announcement announcement)
    {
        if (ModelState.IsValid)
        {
            announcement.CreatedBy = User.Identity?.Name ?? "system";
            await _announcementService.CreateAsync(announcement);
            _dashboardService.InvalidateCache();

            // Send real-time update
            await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");

            return RedirectToAction(nameof(Index));
        }
        return View(announcement);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var announcement = await _announcementService.GetByIdAsync(id);
        if (announcement == null)
        {
            return NotFound();
        }

        return View(announcement);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, Announcement announcement)
    {
        if (id != announcement.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                announcement.UpdatedBy = User.Identity?.Name ?? "system";
                await _announcementService.UpdateAsync(announcement);
                _dashboardService.InvalidateCache();

                // Send real-time update
                await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");

                return RedirectToAction(nameof(Index));
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating announcement {AnnouncementId}", id);
                ModelState.AddModelError(string.Empty, "An error occurred while updating the announcement.");
            }
        }
        return View(announcement);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (await _announcementService.GetByIdAsync(id) == null)
        {
            return NotFound();
        }

        await _announcementService.DeleteAsync(id);
        _dashboardService.InvalidateCache();

        // Send real-time update
        await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(Guid id)
    {
        var announcement = await _announcementService.GetByIdAsync(id);
        if (announcement == null)
        {
            return NotFound();
        }

        announcement.IsEnabled = !announcement.IsEnabled;
        announcement.UpdatedBy = User.Identity?.Name ?? "system";
        await _announcementService.UpdateAsync(announcement);
        _dashboardService.InvalidateCache();

        // Send real-time update
        await _hubContext.Clients.All.SendAsync("ReceiveAnnouncement");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Preview([FromBody] string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return Json(new { html = "" });
        }

        var html = _markdownRenderer.Render(markdown);
        return Json(new { html });
    }
}
