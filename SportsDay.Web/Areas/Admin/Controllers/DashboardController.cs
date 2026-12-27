using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.Areas.Admin.Controllers;

[Area("Admin")]
//[Authorize(Roles = "Administrator")]
public class DashboardController : AdminBaseController
{
    private readonly IDashboardService _dashboardService;
    private readonly IPointStandingsTriggerService _pointStandingsTriggerService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IDashboardService dashboardService,
        IPointStandingsTriggerService pointStandingsTriggerService,
        ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _pointStandingsTriggerService = pointStandingsTriggerService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        try
        {
            _logger.LogInformation("Loading admin dashboard");
            var viewModel = await _dashboardService.GetAdminDashboardAsync();
            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading admin dashboard");
            TempData["Error"] = "An error occurred while loading the dashboard.";
            return View(new SportsDay.Lib.ViewModels.AdminDashboardViewModel());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RefreshCache()
    {
        _logger.LogInformation("Manually invalidating dashboard cache");
        _dashboardService.InvalidateCache();
        TempData["Success"] = "Dashboard cache has been refreshed.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Queues a full active-tournament standings rebuild.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateActiveTournamentPoints()
    {
        await QueueUpdateAsync(
            () => _pointStandingsTriggerService.QueueActiveTournamentAsync(GetUpdatedBy()),
            "Active tournament standings");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Queues an active-tournament standings rebuild for one house.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateHousePoints(int houseId)
    {
        await QueueUpdateAsync(
            () => _pointStandingsTriggerService.QueueActiveTournamentHouseAsync(houseId, GetUpdatedBy()),
            "House standings");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Queues an athlete point-total refresh.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateParticipantPoints(Guid participantId)
    {
        await QueueUpdateAsync(
            () => _pointStandingsTriggerService.QueueParticipantAsync(participantId, GetUpdatedBy()),
            "Athlete points");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Queues an event point-allocation refresh.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEventPoints(Guid eventId)
    {
        await QueueUpdateAsync(
            () => _pointStandingsTriggerService.QueueEventAsync(eventId, GetUpdatedBy()),
            "Event points");
        return RedirectToAction(nameof(Index));
    }

    private async Task QueueUpdateAsync(
        Func<Task<SportsDay.Lib.Workers.PointStandingsUpdateQueueResult>> queueUpdate,
        string updateName)
    {
        try
        {
            var result = await queueUpdate();
            if (result.IsQueued)
            {
                TempData["Success"] = $"{updateName} update has been queued.";
            }
            else
            {
                TempData["Error"] = $"{updateName} was requested recently. Try again after {result.AvailableAt: h:mm tt}.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error queueing {UpdateName} update", updateName);
            TempData["Error"] = $"Unable to queue the {updateName.ToLowerInvariant()} update.";
        }
    }

    private string GetUpdatedBy()
    {
        return User.Identity?.Name ?? "System";
    }
}
