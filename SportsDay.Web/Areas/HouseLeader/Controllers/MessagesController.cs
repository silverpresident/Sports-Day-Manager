using Microsoft.AspNetCore.Mvc;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Web.Filters;
using SportsDay.Web.Models;
using SportsDay.Web.Services;

namespace SportsDay.Web.Areas.HouseLeader.Controllers;

/// <summary>Displays messages for the selected house.</summary>
[ServiceFilter(typeof(HouseLeaderHouseFilter))]
public class MessagesController : HouseLeaderBaseController
{
    private readonly IHouseMessageService _messageService;
    private readonly IAnnouncementMarkdownRenderer _markdownRenderer;
    private readonly ILogger<MessagesController> _logger;

    /// <summary>Initializes the controller.</summary>
    public MessagesController(IHouseMessageService messageService, IAnnouncementMarkdownRenderer markdownRenderer, ILogger<MessagesController> logger)
    {
        _messageService = messageService;
        _markdownRenderer = markdownRenderer;
        _logger = logger;
    }

    /// <summary>Lists messages for the selected house.</summary>
    public async Task<IActionResult> Index()
    {
        if (SelectedHouseId is not int houseId) return RedirectToAction("Select", "Dashboard");
        var messages = (await _messageService.GetByHouseIdAsync(houseId)).Select(message => new HouseLeaderMessageViewModel
        {
            Id = message.Id, Subject = message.Subject, BodyHtml = _markdownRenderer.Render(message.Body),
            SenderName = message.SenderName, SentAt = message.SentAt, IsRead = message.IsRead
        });
        return View(messages);
    }

    /// <summary>Displays a message for the selected house and marks it read.</summary>
    public async Task<IActionResult> Details(Guid id)
    {
        if (SelectedHouseId is not int houseId) return RedirectToAction("Select", "Dashboard");

        try
        {
            var message = await _messageService.GetByIdAsync(id);
            if (message == null || message.HouseId != houseId) return NotFound();
            await _messageService.MarkAsReadAsync(id, User.Identity?.Name ?? "House Leader");
            return View(new HouseLeaderMessageViewModel
            {
                Id = message.Id, Subject = message.Subject, BodyHtml = _markdownRenderer.Render(message.Body),
                SenderName = message.SenderName, SentAt = message.SentAt, IsRead = true
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error displaying house message {MessageId}", id);
            TempData["Error"] = "The message could not be displayed.";
            return RedirectToAction(nameof(Index));
        }
    }

    /// <summary>Marks a selected-house message as read.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        try
        {
            var message = await _messageService.GetByIdAsync(id);
            if (message == null || message.HouseId != SelectedHouseId) return NotFound();
            await _messageService.MarkAsReadAsync(id, User.Identity?.Name ?? "House Leader");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking house message {MessageId} as read", id);
            TempData["Error"] = "The message could not be marked as read.";
        }
        return RedirectToAction(nameof(Index));
    }
}
