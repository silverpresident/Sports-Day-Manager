using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Models;
using SportsDay.Web.Services;

namespace SportsDay.Web.Areas.Admin.Controllers;

/// <summary>Manages messages sent to individual houses.</summary>
public class HouseMessagesController : AdminBaseController
{
    private readonly IHouseMessageService _messageService;
    private readonly IHouseService _houseService;
    private readonly ILogger<HouseMessagesController> _logger;
    private readonly IAnnouncementMarkdownRenderer _markdownRenderer;

    /// <summary>Initializes the controller.</summary>
    public HouseMessagesController(IHouseMessageService messageService, IHouseService houseService,
        IAnnouncementMarkdownRenderer markdownRenderer, ILogger<HouseMessagesController> logger)
    {
        _messageService = messageService;
        _houseService = houseService;
        _markdownRenderer = markdownRenderer;
        _logger = logger;
    }

    /// <summary>Displays a complete house message and its audit metadata.</summary>
    public async Task<IActionResult> Details(Guid id)
    {
        var message = await _messageService.GetByIdAsync(id);
        if (message == null) return NotFound();
        var house = await _houseService.GetByIdAsync(message.HouseId);
        if (house == null) return NotFound();

        return View(new AdminHouseMessageDetailsViewModel
        {
            Id = message.Id, HouseId = message.HouseId, HouseName = house.Name, Subject = message.Subject,
            BodyHtml = _markdownRenderer.Render(message.Body), SenderName = message.SenderName,
            SentAt = message.SentAt, IsRead = message.IsRead, CreatedAt = message.CreatedAt,
            CreatedBy = message.CreatedBy, UpdatedAt = message.UpdatedAt, UpdatedBy = message.UpdatedBy
        });
    }

    /// <summary>Lists active messages for all houses.</summary>
    public async Task<IActionResult> Index()
    {
        var messages = (await _messageService.GetAllAsync()).Select(message => new AdminHouseMessageViewModel
        {
            Id = message.Id, HouseId = message.HouseId, HouseName = message.House.Name, Subject = message.Subject,
            SenderName = message.SenderName, SentAt = message.SentAt, IsRead = message.IsRead
        });
        return View(messages);
    }

    /// <summary>Displays the message creation form.</summary>
    public async Task<IActionResult> Create()
    {
        await PopulateHousesAsync();
        return View(new HouseMessageFormViewModel());
    }

    /// <summary>Creates a message for a house.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HouseMessageFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateHousesAsync();
            return View(model);
        }

        try
        {
            await _messageService.CreateAsync(new HouseMessage
            {
                HouseId = model.HouseId, Subject = model.Subject, Body = model.Body,
                SenderName = User.Identity?.Name ?? "Administrator", CreatedBy = User.Identity?.Name ?? "system"
            });
            TempData["Success"] = "House message sent.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating house message for house {HouseId}", model.HouseId);
            ModelState.AddModelError(string.Empty, "The message could not be sent. Please try again.");
            await PopulateHousesAsync();
            return View(model);
        }
    }

    /// <summary>Displays the message edit form.</summary>
    public async Task<IActionResult> Edit(Guid id)
    {
        var message = await _messageService.GetByIdAsync(id);
        if (message == null) return NotFound();
        await PopulateHousesAsync();
        return View(new HouseMessageFormViewModel { Id = message.Id, HouseId = message.HouseId, Subject = message.Subject, Body = message.Body });
    }

    /// <summary>Updates a message.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, HouseMessageFormViewModel model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid)
        {
            await PopulateHousesAsync();
            return View(model);
        }

        try
        {
            var message = await _messageService.GetByIdAsync(id);
            if (message == null) return NotFound();
            message.HouseId = model.HouseId;
            message.Subject = model.Subject;
            message.Body = model.Body;
            message.UpdatedBy = User.Identity?.Name ?? "Administrator";
            await _messageService.UpdateAsync(message);
            TempData["Success"] = "House message updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating house message {MessageId}", id);
            ModelState.AddModelError(string.Empty, "The message could not be updated. Please try again.");
            await PopulateHousesAsync();
            return View(model);
        }
    }

    /// <summary>Soft-deletes a message.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _messageService.SoftDeleteAsync(id, User.Identity?.Name ?? "Administrator");
            TempData["Success"] = "House message deleted.";
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting house message {MessageId}", id);
            TempData["Error"] = "The message could not be deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateHousesAsync()
    {
        ViewBag.Houses = new SelectList(await _houseService.GetAllAsync(), "Id", "Name");
    }
}
