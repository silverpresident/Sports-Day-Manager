using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SportsDay.Lib.Data;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services;
using SportsDay.Web.Hubs;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Services.Interfaces;
using Microsoft.Extensions.Logging;
using SportsDay.Web.Models;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Web.Areas.Admin.Controllers;

[Area("Admin")]
//[Authorize(Roles = "Administrator")]
public class EventsController : AdminBaseController
{
    private readonly SportsDayDbContext _context;
    private readonly ITournamentService _tournamentService;
    private readonly IEventService _eventService;
    private readonly IParticipantService _participantService;
    private readonly IResultService _resultService;
    private readonly IHubContext<SportsHub> _hubContext;
    private readonly ILogger<EventsController> _logger;
    private readonly IDashboardService _dashboardService;

    public EventsController(
        SportsDayDbContext context,
        ITournamentService tournamentService,
        IEventService eventService,
        IParticipantService participantService,
        IResultService resultService,
        IHubContext<SportsHub> hubContext,
        ILogger<EventsController> logger,
        IDashboardService dashboardService)
    {
        _context = context;
        _tournamentService = tournamentService;
        _eventService = eventService;
        _participantService = participantService;
        _resultService = resultService;
        _hubContext = hubContext;
        _logger = logger;
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index(string statusFilter)
    {
        try
        {
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                TempData["Error"] = "No active tournament found. Please activate a tournament first.";
                return RedirectToAction("Index", "Tournaments", new { area = "Admin" });
            }

            var events = await _eventService.GetByTournamentIdAsync(activeTournament.Id);

            if (!string.IsNullOrEmpty(statusFilter) && Enum.TryParse<EventStatus>(statusFilter, out var parsedStatus))
            {
                events = events.Where(e => e.Status == parsedStatus);
            }

            ViewBag.ActiveTournament = activeTournament;
            ViewBag.CurrentFilter = statusFilter;

            return View(events.OrderBy(e => e.EventNumber).Select(EventFormViewModel.FromEntity).ToList());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading events index");
            TempData["Error"] = "An error occurred while loading events.";
            return RedirectToAction("Index", "Dashboard");
        }
    }

    public async Task<IActionResult> Details(Guid id)
    {
        try
        {
            var evt = await _eventService.GetByIdWithResultsAsync(id);
            if (evt == null)
            {
                return NotFound();
            }

            // Get eligible participants for adding to event
            var eligibleParticipants = await _eventService.GetEligibleParticipantsAsync(id);
            ViewBag.EligibleParticipants = eligibleParticipants;

            return View(EventFormViewModel.FromEntity(evt));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading event details for {EventId}", id);
            TempData["Error"] = "An error occurred while loading event details.";
            return RedirectToAction(nameof(Index));
        }
    }

    public async Task<IActionResult> Create()
    {
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Error"] = "No active tournament found. Please activate a tournament first.";
            return RedirectToAction("Index", "Tournaments", new { area = "Admin" });
        }

        await PopulateViewBagAsync(activeTournament.Id);
        return View(new EventFormViewModel { TournamentId = activeTournament.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EventFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var evt = model.ToEntity(createdBy: User.Identity?.Name ?? "system");
                var createdEvent = await _eventService.CreateAsync(evt);
                _dashboardService.InvalidateCache();
                
                _logger.LogInformation("Event {EventName} created by {User}", evt.Name, evt.CreatedBy);
                TempData["Success"] = $"Event '{evt.Name}' created successfully.";
                
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating event {EventName}", model.Name);
                ModelState.AddModelError("", "An error occurred while creating the event.");
            }
        }

        await PopulateViewBagAsync(model.TournamentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var evt = await _eventService.GetByIdAsync(id);
        if (evt == null)
        {
            return NotFound();
        }

        await PopulateViewBagAsync(evt.TournamentId);
        return View(EventFormViewModel.FromEntity(evt));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, EventFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                var existing = await _eventService.GetByIdAsync(id);
                if (existing == null) return NotFound();
                var evt = model.ToEntity(updatedBy: User.Identity?.Name ?? "system");
                evt.CreatedAt = existing.CreatedAt;
                evt.CreatedBy = existing.CreatedBy;
                await _eventService.UpdateAsync(evt);
                _dashboardService.InvalidateCache();
                
                _logger.LogInformation("Event {EventId} updated by {User}", evt.Id, evt.UpdatedBy);
                TempData["Success"] = $"Event '{evt.Name}' updated successfully.";
                
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _eventService.ExistsAsync(id))
                {
                    return NotFound();
                }
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating event {EventId}", id);
                ModelState.AddModelError("", "An error occurred while updating the event.");
            }
        }

        await PopulateViewBagAsync(model.TournamentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            if (!await _eventService.ExistsAsync(id))
            {
                return NotFound();
            }

            await _eventService.DeleteAsync(id);
            _dashboardService.InvalidateCache();
            _logger.LogInformation("Event {EventId} deleted by {User}", id, User.Identity?.Name);
            TempData["Success"] = "Event deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting event {EventId}", id);
            TempData["Error"] = "An error occurred while deleting the event.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(Guid id, EventStatus status)
    {
        try
        {
            var evt = await _eventService.GetByIdAsync(id);
            if (evt == null)
            {
                return NotFound();
            }

            evt.Status = status;
            evt.UpdatedBy = User.Identity?.Name ?? "system";
            await _eventService.UpdateAsync(evt);

            var update = new EventUpdate
            {
                Id = Guid.NewGuid(),
                EventId = evt.Id,
                TournamentId = evt.TournamentId,
                Message = $"Event status changed to {status}",
                CreatedAt = DateTime.Now,
                CreatedBy = evt.UpdatedBy
            };
            _context.EventUpdates.Add(update);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", evt.Name, status.ToString());
            _logger.LogInformation("Event {EventId} status changed to {Status} by {User}", id, status, evt.UpdatedBy);

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for event {EventId}", id);
            TempData["Error"] = "An error occurred while updating the event status.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddParticipant(Guid eventId, Guid participantId)
    {
        try
        {
            var createdBy = User.Identity?.Name ?? "system";
            await _eventService.AddParticipantToEventAsync(eventId, participantId, createdBy);
            
            TempData["Success"] = "Participant added to event successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding participant {ParticipantId} to event {EventId}", participantId, eventId);
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = eventId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveParticipant(Guid eventId, Guid participantId)
    {
        try
        {
            await _eventService.RemoveParticipantFromEventAsync(eventId, participantId);
            TempData["Success"] = "Participant removed from event successfully.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing participant {ParticipantId} from event {EventId}", participantId, eventId);
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id = eventId });
    }

    public async Task<IActionResult> EnterResults(Guid id)
    {
        try
        {
            var evt = await _eventService.GetByIdWithResultsAsync(id);
            if (evt == null)
            {
                return NotFound();
            }

            return View(EventFormViewModel.FromEntity(evt));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading enter results for event {EventId}", id);
            TempData["Error"] = "An error occurred while loading the results entry form.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnterResults(Guid id, List<ResultEntryModel> results, string action)
    {
        try
        {
            var evt = await _eventService.GetByIdAsync(id);
            if (evt == null)
            {
                return NotFound();
            }

            var updatedBy = User.Identity?.Name ?? "system";
            var resultUpdates = results.Select(result => new ResultUpdateRequest
            {
                ResultId = result.ResultId,
                Placement = result.Placement,
                SpeedOrDistance = result.SpeedOrDistance,
                ResultLabel = result.IsDNS ? "DNS"
                    : result.IsDNF ? "DNF"
                    : result.IsDisqualified ? "DQ"
                    : null
            });
            await _resultService.UpdateEventResultsAsync(id, resultUpdates, updatedBy);

            await _hubContext.Clients.All.SendAsync(
                "ReceiveResult",
                evt.Name,
                string.Empty,
                "Results updated");

            // If action is publish, mark event as published and create event update
            if (action == "publish")
            {
                evt.IsPublished = true;
                evt.Status = EventStatus.Scored;
                await _context.SaveChangesAsync();

                // Create event update
                var update = new EventUpdate
                {
                    Id = Guid.NewGuid(),
                    EventId = evt.Id,
                    TournamentId = evt.TournamentId,
                    Message = $"Results published for {evt.Name}",
                    CreatedAt = DateTime.Now
                };
                _context.EventUpdates.Add(update);
                await _context.SaveChangesAsync();

                // Send real-time update
                await _hubContext.Clients.All.SendAsync("ReceiveEventUpdate", evt.Name, "Results Published");

                TempData["Success"] = "Results saved, published, and marked as scored successfully.";
            }
            else
            {
                TempData["Success"] = "Results saved successfully.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving results for event {EventId}", id);
            TempData["Error"] = "An error occurred while saving results.";
            return RedirectToAction(nameof(EnterResults), new { id });
        }
    }

    private Task PopulateViewBagAsync(Guid tournamentId)
    {
        ViewBag.Divisions = new SelectList(Enum.GetValues(typeof(DivisionType)).Cast<DivisionType>().Select(d => new { Id = (int)d, Name = d.ToString() }), "Id", "Name");

        // Event classes
        ViewBag.Classes = new SelectList(Enum.GetValues(typeof(EventClass))
            .Cast<EventClass>()
            .Select(c => new
            {
                Id = (int)c,
                Name = c == EventClass.Open ? "Open" : $"Class {(int)c}"
            }), "Id", "Name");

        // Event types
        ViewBag.Types = new SelectList(Enum.GetValues(typeof(EventType))
            .Cast<EventType>()
            .Select(t => new
            {
                Id = t,
                Name = t.ToString()
            }), "Id", "Name");

        // Categories
        ViewBag.Categories = new List<SelectListItem>
        {
            new SelectListItem { Value = "Track", Text = "Track" },
            new SelectListItem { Value = "Field", Text = "Field" },
            new SelectListItem { Value = "Other", Text = "Other" }
        };

        // Point systems
        ViewBag.PointSystems = new List<SelectListItem>
        {
            new SelectListItem { Value = "9,7,6,5,4,3,2,1", Text = "9,7,6,5,4,3,2,1" },
            new SelectListItem { Value = "12,10,9,8,7,6,1", Text = "12,10,9,8,7,6,1" }
        };

        // Event statuses
        ViewBag.Statuses = new SelectList(Enum.GetValues(typeof(EventStatus))
            .Cast<EventStatus>()
            .Select(s => new SelectListItem
            {
                Value = s.ToString(),
                Text = s.ToString()
            }), "Value", "Text");

        return Task.CompletedTask;
    }
}
