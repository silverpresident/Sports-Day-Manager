using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;
using SportsDay.Web.Filters;

namespace SportsDay.Web.Areas.HouseLeader.Controllers;

/// <summary>
/// Controller for managing event registrations for house participants
/// </summary>
[ServiceFilter(typeof(HouseLeaderHouseFilter))]
public class EventsController : HouseLeaderBaseController
{
    private readonly IHouseLeaderService _houseLeaderService;
    private readonly IHouseService _houseService;
    private readonly IParticipantService _participantService;
    private readonly IEventService _eventService;
    private readonly ITournamentService _tournamentService;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        IHouseLeaderService houseLeaderService,
        IHouseService houseService,
        IParticipantService participantService,
        IEventService eventService,
        ITournamentService tournamentService,
        UserManager<IdentityUser> userManager,
        ILogger<EventsController> logger)
    {
        _houseLeaderService = houseLeaderService;
        _houseService = houseService;
        _participantService = participantService;
        _eventService = eventService;
        _tournamentService = tournamentService;
        _userManager = userManager;
        _logger = logger;
    }

    /// <summary>
    /// List all events with participant registration counts
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Warning"] = "No active tournament at this time.";
            return RedirectToAction("Index", "Dashboard");
        }

        var events = await _eventService.GetByTournamentIdAsync(activeTournament.Id);
        var eventViewModels = new List<HouseLeaderEventViewModel>();

        foreach (var evt in events.OrderBy(e => e.EventNumber))
        {
            var registrations = await _eventService.GetRegistrationsByEventAsync(evt.Id);
            var houseParticipants = registrations
                .Where(result => result.HouseId == selectedHouse.Id)
                .Select(result => result.Participant)
                .ToList();

            eventViewModels.Add(new HouseLeaderEventViewModel
            {
                Event = evt,
                HouseParticipantCount = houseParticipants.Count,
                TotalParticipantCount = registrations.Count(),
                HouseParticipants = houseParticipants
            });
        }

        var viewModel = new HouseLeaderEventsViewModel
        {
            House = selectedHouse,
            ActiveTournament = activeTournament,
            Events = eventViewModels
        };

        return View(viewModel);
    }

    /// <summary>
    /// View event details with registered participants
    /// </summary>
    public async Task<IActionResult> Details(Guid id)
    {
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var evt = await _eventService.GetByIdWithResultsAsync(id);
        if (evt == null)
        {
            TempData["Error"] = "Event not found.";
            return RedirectToAction(nameof(Index));
        }

        var registrations = await _eventService.GetRegistrationsByEventAsync(evt.Id);
        var houseParticipants = registrations
            .Where(result => result.HouseId == selectedHouse.Id)
            .Select(result => result.Participant)
            .ToList();

        var eventViewModel = new HouseLeaderEventViewModel
        {
            Event = evt,
            HouseParticipantCount = houseParticipants.Count,
            TotalParticipantCount = registrations.Count(),
            HouseParticipants = houseParticipants
        };

        ViewBag.House = selectedHouse;
        return View(eventViewModel);
    }

    /// <summary>
    /// GET: Register a participant to an event
    /// </summary>
    public async Task<IActionResult> RegisterParticipant(Guid id)
    {
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var evt = await _eventService.GetByIdAsync(id);
        if (evt == null)
        {
            TempData["Error"] = "Event not found.";
            return RedirectToAction(nameof(Index));
        }

        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Error"] = "No active tournament.";
            return RedirectToAction("Index", "Dashboard");
        }

        // Get all participants from this house for the active tournament
        var allHouseParticipants = await _participantService.GetByTournamentAndHouseAsync(
            activeTournament.Id, selectedHouse.Id);

        // Get participants already registered for this event
        var registeredParticipantIds = (await _eventService.GetRegistrationsByEventAsync(evt.Id))
            .Where(result => result.HouseId == selectedHouse.Id)
            .Select(result => result.ParticipantId)
            .ToList();

        // Filter to eligible participants (matching gender and class)
        var eligibleParticipants = allHouseParticipants
            .Where(p => p.GenderGroup == evt.GenderGroup || evt.GenderGroup == Lib.Enums.DivisionType.Open)
            .Where(p => p.ClassGroupNumber == evt.ClassGroupNumber || evt.ClassGroupNumber == (int)Lib.Enums.EventClass.Open)
            .ToList();

        // Get available participants (not already registered)
        var availableParticipants = eligibleParticipants
            .Where(p => !registeredParticipantIds.Contains(p.Id))
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ToList();

        // Keep previously registered participants visible even when a later age/classification
        // update means they are no longer eligible for this event.
        var registeredParticipants = allHouseParticipants
            .Where(p => registeredParticipantIds.Contains(p.Id))
            .OrderBy(p => p.LastName)
            .ThenBy(p => p.FirstName)
            .ToList();

        var viewModel = new RegisterParticipantToEventViewModel
        {
            Event = evt,
            House = selectedHouse,
            AvailableParticipants = availableParticipants,
            RegisteredParticipants = registeredParticipants
        };

        return View(viewModel);
    }

    /// <summary>
    /// POST: Register a participant to an event
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterParticipant(Guid id, Guid participantId)
    {
        var userId = _userManager.GetUserId(User);
        /* if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        } */

        try
        {
            var selectedHouse = await GetSelectedHouseAsync();
            if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

            var evt = await _eventService.GetByIdAsync(id);
            if (evt == null)
            {
                TempData["Error"] = "Event not found.";
                return RedirectToAction(nameof(Index));
            }

            var participant = await _participantService.GetByIdAsync(participantId);
            if (participant == null)
            {
                TempData["Error"] = "Participant not found.";
                return RedirectToAction(nameof(RegisterParticipant), new { id });
            }

            // Verify participant belongs to house leader's house
            if (participant.HouseId != selectedHouse.Id)
            {
                TempData["Error"] = "You can only register participants from your own house.";
                return RedirectToAction(nameof(RegisterParticipant), new { id });
            }

            var registrations = await _eventService.GetRegistrationsByEventAsync(id);
            var existingResult = registrations.FirstOrDefault(result => result.ParticipantId == participantId);

            if (existingResult != null)
            {
                TempData["Warning"] = $"{participant.FullName} is already registered for this event.";
                return RedirectToAction(nameof(RegisterParticipant), new { id });
            }

            // Check participant limit
            if (evt.ParticipantLimit > 0)
            {
                var currentCount = registrations.Count(result => result.HouseId == selectedHouse.Id);

                if (currentCount >= evt.ParticipantLimit)
                {
                    TempData["Error"] = $"This event has reached the maximum number of participants per house ({evt.ParticipantLimit}).";
                    return RedirectToAction(nameof(RegisterParticipant), new { id });
                }
            }

            await _eventService.AddParticipantToEventAsync(id, participantId, userId ?? "system");

            TempData["Success"] = $"{participant.FullName} has been registered for {evt.Name}.";
            _logger.LogInformation("House leader {UserId} registered participant {ParticipantId} for event {EventId}",
                userId, participantId, id);

            return RedirectToAction(nameof(RegisterParticipant), new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering participant {ParticipantId} for event {EventId}", participantId, id);
            TempData["Error"] = "An error occurred while registering the participant. Please try again.";
            return RedirectToAction(nameof(RegisterParticipant), new { id });
        }
    }

    /// <summary>
    /// POST: Unregister a participant from an event
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnregisterParticipant(Guid eventId, Guid participantId)
    {
        var userId = _userManager.GetUserId(User);
       /*  if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        } */

        try
        {
            var selectedHouse = await GetSelectedHouseAsync();
            if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

            var result = (await _eventService.GetRegistrationsByEventAsync(eventId))
                .FirstOrDefault(registration => registration.ParticipantId == participantId);

            if (result == null)
            {
                TempData["Error"] = "Registration not found.";
                return RedirectToAction(nameof(RegisterParticipant), new { id = eventId });
            }

            // Verify participant belongs to house leader's house
            if (result.HouseId != selectedHouse.Id)
            {
                TempData["Error"] = "You can only unregister participants from your own house.";
                return RedirectToAction(nameof(RegisterParticipant), new { id = eventId });
            }

            // Check if result has been entered (has placement or points)
            if (result.Placement.HasValue || result.Points > 0)
            {
                TempData["Error"] = "Cannot unregister a participant who has already received a result.";
                return RedirectToAction(nameof(RegisterParticipant), new { id = eventId });
            }

            var participantName = result.Participant?.FullName;
            var eventName = result.Event?.Name;

            await _eventService.RemoveParticipantFromEventAsync(eventId, participantId);

            TempData["Success"] = $"{participantName} has been unregistered from {eventName}.";
            _logger.LogInformation("House leader {UserId} unregistered participant {ParticipantId} from event {EventId}",
                userId, participantId, eventId);

            return RedirectToAction(nameof(RegisterParticipant), new { id = eventId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unregistering participant {ParticipantId} from event {EventId}", participantId, eventId);
            TempData["Error"] = "An error occurred while unregistering the participant. Please try again.";
            return RedirectToAction(nameof(RegisterParticipant), new { id = eventId });
        }
    }

    private async Task<House?> GetSelectedHouseAsync()
    {
        if (SelectedHouseId is not int houseId)
        {
            TempData["Info"] = "Please select a house to manage.";
            return null;
        }

        return await _houseService.GetByIdAsync(houseId);
    }
}
