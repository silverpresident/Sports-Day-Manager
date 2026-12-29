using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;
using SportsDay.Web.Filters;

namespace SportsDay.Web.Areas.HouseLeader.Controllers;

/// <summary>
/// Controller for managing house participants
/// </summary>
[ServiceFilter(typeof(HouseLeaderHouseFilter))]
public class ParticipantsController : HouseLeaderBaseController
{
    private readonly IHouseLeaderService _houseLeaderService;
    private readonly IHouseService _houseService;
    private readonly IParticipantService _participantService;
    private readonly IEventService _eventService;
    private readonly ITournamentService _tournamentService;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILogger<ParticipantsController> _logger;

    public ParticipantsController(
        IHouseLeaderService houseLeaderService,
        IHouseService houseService,
        IParticipantService participantService,
        IEventService eventService,
        ITournamentService tournamentService,
        UserManager<IdentityUser> userManager,
        ILogger<ParticipantsController> logger)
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
    /// List all participants for the house leader's house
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

        var participants = await _participantService.GetByTournamentAndHouseAsync(
            activeTournament.Id, selectedHouse.Id);

        var viewModel = new HouseLeaderDashboardViewModel
        {
            House = selectedHouse,
            ActiveTournament = activeTournament,
            Participants = participants.OrderBy(p => p.LastName).ThenBy(p => p.FirstName).ToList()
        };

        return View(viewModel);
    }

    /// <summary>
    /// Displays a selected-house participant and their event registrations and points.
    /// </summary>
    public async Task<IActionResult> Details(Guid id)
    {
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var participant = await _participantService.GetByIdAsync(id);
        if (participant == null || participant.HouseId != selectedHouse.Id)
        {
            TempData["Error"] = "Participant not found in the selected house.";
            return RedirectToAction(nameof(Index));
        }

        var results = participant.Results
            .OrderBy(result => result.Event.EventNumber)
            .ToList();

        return View(new ParticipantDetailsViewModel
        {
            Participant = participant,
            House = selectedHouse,
            Results = results
        });
    }

    /// <summary>
    /// GET: Add a new participant
    /// </summary>
    public async Task<IActionResult> Add()
    {
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (activeTournament == null)
        {
            TempData["Error"] = "No active tournament at this time. Please wait for a tournament to be activated.";
            return RedirectToAction("Index", "Dashboard");
        }

        var viewModel = new AddParticipantViewModel
        {
            House = selectedHouse,
            ActiveTournament = activeTournament,
            Participant = new Participant 
            { 
                HouseId = selectedHouse.Id, 
                TournamentId = activeTournament.Id 
            }
        };

        SetupParticipantViewBag();
        return View(viewModel);
    }

    /// <summary>
    /// POST: Add a new participant
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(AddParticipantViewModel viewModel)
    {
        var userId = _userManager.GetUserId(User);
        /* if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        }
 */
        try
        {
            var selectedHouse = await GetSelectedHouseAsync();
            if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (activeTournament == null)
            {
                TempData["Error"] = "No active tournament at this time.";
                return RedirectToAction("Index", "Dashboard");
            }

            // Ensure participant is for the house leader's house
            viewModel.Participant.HouseId = selectedHouse.Id;
            viewModel.Participant.TournamentId = activeTournament.Id;
            viewModel.Participant.CreatedBy = userId!;

            await _participantService.CreateAsync(viewModel.Participant);

            TempData["Success"] = $"Participant {viewModel.Participant.FullName} has been successfully added!";
            _logger.LogInformation("House leader {UserId} added participant {ParticipantName} for house {HouseId}",
                userId, viewModel.Participant.FullName, selectedHouse.Id);

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding participant by user {UserId}", userId);
            TempData["Error"] = "An error occurred while adding the participant. Please try again.";

            var selectedHouse = await GetSelectedHouseAsync();
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();

            if (selectedHouse == null || activeTournament == null) return RedirectToAction("Select", "Dashboard");
            viewModel.House = selectedHouse;
            viewModel.ActiveTournament = activeTournament!;

            SetupParticipantViewBag();
            return View(viewModel);
        }
    }

    /// <summary>
    /// GET: Edit a participant
    /// </summary>
    public async Task<IActionResult> Edit(Guid id)
    {
        var userId = _userManager.GetUserId(User);
        /* if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        } */

        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var participant = await _participantService.GetByIdAsync(id);
        if (participant == null)
        {
            TempData["Error"] = "Participant not found.";
            return RedirectToAction(nameof(Index));
        }

        // Verify participant belongs to house leader's house
        if (participant.HouseId != selectedHouse.Id)
        {
            TempData["Error"] = "You can only edit participants from your own house.";
            return RedirectToAction(nameof(Index));
        }

        var activeTournament = await _tournamentService.GetActiveTournamentAsync();

        var viewModel = new AddParticipantViewModel
        {
            House = selectedHouse,
            ActiveTournament = activeTournament!,
            Participant = participant
        };

        SetupParticipantViewBag();
        return View(viewModel);
    }

    /// <summary>
    /// POST: Edit a participant
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AddParticipantViewModel viewModel)
    {
        if (id != viewModel.Participant.Id)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);
        /* if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        } */

        try
        {
            var selectedHouse = await GetSelectedHouseAsync();
            if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

            // Verify participant belongs to house leader's house
            if (viewModel.Participant.HouseId != selectedHouse.Id)
            {
                TempData["Error"] = "You can only edit participants from your own house.";
                return RedirectToAction(nameof(Index));
            }

            viewModel.Participant.UpdatedBy = userId;
            await _participantService.UpdateAsync(viewModel.Participant);

            TempData["Success"] = $"Participant {viewModel.Participant.FullName} has been successfully updated!";
            _logger.LogInformation("House leader {UserId} updated participant {ParticipantId}", userId, id);

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating participant {ParticipantId} by user {UserId}", id, userId);
            TempData["Error"] = "An error occurred while updating the participant. Please try again.";

            var selectedHouse = await GetSelectedHouseAsync();
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();

            if (selectedHouse == null || activeTournament == null) return RedirectToAction("Select", "Dashboard");
            viewModel.House = selectedHouse;
            viewModel.ActiveTournament = activeTournament!;

            SetupParticipantViewBag();
            return View(viewModel);
        }
    }

    /// <summary>
    /// GET: Delete a participant
    /// </summary>
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = _userManager.GetUserId(User);
        /* if (string.IsNullOrEmpty(userId))
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        }
 */
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var participant = await _participantService.GetByIdAsync(id);
        if (participant == null)
        {
            TempData["Error"] = "Participant not found.";
            return RedirectToAction(nameof(Index));
        }

        // Verify participant belongs to house leader's house
        if (participant.HouseId != selectedHouse.Id)
        {
            TempData["Error"] = "You can only delete participants from your own house.";
            return RedirectToAction(nameof(Index));
        }

        if (participant.Results.Any())
        {
            TempData["Error"] = "Participants assigned to events cannot be deleted. Remove their event assignments first.";
            return RedirectToAction(nameof(Index));
        }

        ViewBag.House = selectedHouse;
        return View(participant);
    }

    /// <summary>
    /// POST: Confirm delete a participant
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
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

            var participant = await _participantService.GetByIdAsync(id);
            if (participant == null)
            {
                TempData["Error"] = "Participant not found.";
                return RedirectToAction(nameof(Index));
            }

            // Verify participant belongs to house leader's house
            if (participant.HouseId != selectedHouse.Id)
            {
                TempData["Error"] = "You can only delete participants from your own house.";
                return RedirectToAction(nameof(Index));
            }

            if (participant.Results.Any())
            {
                TempData["Error"] = "Participants assigned to events cannot be deleted. Remove their event assignments first.";
                return RedirectToAction(nameof(Index));
            }

            var participantName = participant.FullName;
            await _participantService.DeleteAsync(id);

            TempData["Success"] = $"Participant {participantName} has been successfully deleted.";
            _logger.LogInformation("House leader {UserId} deleted participant {ParticipantId}", userId, id);

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting participant {ParticipantId} by user {UserId}", id, userId);
            TempData["Error"] = "An error occurred while deleting the participant. Please try again.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>
    /// Displays the active-tournament events available to the selected participant.
    /// </summary>
    public async Task<IActionResult> AssignEvent(Guid id)
    {
        var selectedHouse = await GetSelectedHouseAsync();
        if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

        var participant = await _participantService.GetByIdAsync(id);
        var activeTournament = await _tournamentService.GetActiveTournamentAsync();
        if (participant == null || activeTournament == null ||
            participant.HouseId != selectedHouse.Id || participant.TournamentId != activeTournament.Id)
        {
            TempData["Error"] = "Participant not found in the selected house's active tournament.";
            return RedirectToAction(nameof(Index));
        }

        var events = await GetEligibleEventsAsync(participant, activeTournament.Id);
        return View(new AssignParticipantToEventViewModel
        {
            Participant = participant,
            House = selectedHouse,
            AvailableEvents = events
        });
    }

    /// <summary>
    /// Assigns a selected-house participant to an eligible event.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignEvent(Guid id, Guid selectedEventId)
    {
        var userId = _userManager.GetUserId(User);

        try
        {
            var selectedHouse = await GetSelectedHouseAsync();
            if (selectedHouse == null) return RedirectToAction("Select", "Dashboard");

            var participant = await _participantService.GetByIdAsync(id);
            var activeTournament = await _tournamentService.GetActiveTournamentAsync();
            if (participant == null || activeTournament == null ||
                participant.HouseId != selectedHouse.Id || participant.TournamentId != activeTournament.Id)
            {
                TempData["Error"] = "Participant not found in the selected house's active tournament.";
                return RedirectToAction(nameof(Index));
            }

            var eventIds = (await GetEligibleEventsAsync(participant, activeTournament.Id)).Select(evt => evt.Id);
            if (!eventIds.Contains(selectedEventId))
            {
                TempData["Error"] = "Select an eligible event for this participant.";
                return RedirectToAction(nameof(AssignEvent), new { id });
            }

            await _eventService.AddParticipantToEventAsync(selectedEventId, id, userId!);
            TempData["Success"] = $"{participant.FullName} has been assigned to the event.";
            _logger.LogInformation("User {UserId} assigned participant {ParticipantId} to event {EventId} for house {HouseId}",
                userId, id, selectedEventId, selectedHouse.Id);
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning participant {ParticipantId} to event {EventId}", id, selectedEventId);
            TempData["Error"] = "An error occurred while assigning the participant. Please try again.";
            return RedirectToAction(nameof(AssignEvent), new { id });
        }
    }

    private async Task<List<Event>> GetEligibleEventsAsync(Participant participant, Guid tournamentId)
    {
        var events = await _eventService.GetByTournamentIdAsync(tournamentId);
        var candidateEvents = events
            .Where(evt => evt.Status == EventStatus.Scheduled)
            .Where(evt => evt.GenderGroup == DivisionType.Open || evt.GenderGroup == participant.GenderGroup)
            .Where(evt => evt.ClassGroupNumber == (int)EventClass.Open || evt.ClassGroupNumber == participant.ClassGroupNumber)
            .OrderBy(evt => evt.EventNumber)
            .ToList();

        var eligibleEvents = new List<Event>();
        foreach (var evt in candidateEvents)
        {
            var eligibleParticipants = await _eventService.GetEligibleParticipantsAsync(evt.Id);
            if (eligibleParticipants.Any(candidate => candidate.Id == participant.Id))
            {
                eligibleEvents.Add(evt);
            }
        }

        return eligibleEvents;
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

    private void SetupParticipantViewBag()
    {
        ViewBag.GenderGroups = new SelectList(
            new[] { DivisionType.Boys, DivisionType.Girls },
            DivisionType.Boys);
    }
}
