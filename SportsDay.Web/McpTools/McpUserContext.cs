using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace SportsDay.Web.McpTools
{
    /// <summary>
    /// Context provider for MCP tools to retrieve current authenticated user details and permissions.
    /// MCP tools act on behalf of the authenticated user via HttpContext (JWT Bearer or session cookie).
    /// </summary>
    public class McpUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<IdentityUser> _userManager;

        public McpUserContext(
            IHttpContextAccessor httpContextAccessor,
            UserManager<IdentityUser> userManager)
        {
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        public ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

        public string? UserId => User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        public string UserName => User?.Identity?.Name ?? "System";

        public bool IsAdmin => User?.IsInRole("Administrator") == true;

        public bool IsHouseLeader => User?.IsInRole("HouseLeader") == true;

        public bool IsJudge => User?.IsInRole("Judge") == true;

        public bool IsScorekeeper => User?.IsInRole("Scorekeeper") == true;

        public async Task<IdentityUser?> GetCurrentUserAsync()
        {
            if (User == null) return null;
            return await _userManager.GetUserAsync(User);
        }
    }
}
