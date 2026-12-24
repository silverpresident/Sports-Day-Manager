using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SportsDay.Web.Controllers;

/// <summary>
/// Provides safe, user-facing status pages for public MVC requests.
/// </summary>
[AllowAnonymous]
public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorController"/> class.
    /// </summary>
    /// <param name="logger">The logger used to record status-page requests.</param>
    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Displays a safe response for a client error or an unhandled server error.
    /// </summary>
    /// <param name="statusCode">The HTTP status code that initiated the re-executed request.</param>
    /// <returns>A status page with the original HTTP status code.</returns>
    [Route("Error/{statusCode:int}")]
    public IActionResult Index(int statusCode)
    {
        _logger.LogInformation("Rendering public status page for HTTP {StatusCode}", statusCode);
        Response.StatusCode = statusCode;
        return View("StatusCode", statusCode);
    }
}
