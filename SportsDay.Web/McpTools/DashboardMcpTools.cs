using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class DashboardMcpTools
    {
        private readonly IDashboardService _dashboardService;
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;

        public DashboardMcpTools(
            IDashboardService dashboardService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _dashboardService = dashboardService;
            _userContext = userContext;
            _authorizationService = authorizationService;
        }

        [McpServerTool(Name = "get_admin_dashboard_summary")]
        [Description("Gets admin dashboard summary including tournament status and key metrics.")]
        public async Task<AdminDashboardViewModel> GetAdminDashboardSummaryAsync()
        {
            _authorizationService.RequireAdministrator("get_admin_dashboard_summary");
            return await _dashboardService.GetAdminDashboardAsync();
        }

        [McpServerTool(Name = "get_public_dashboard_summary")]
        [Description("Gets public dashboard overview including current standings and ongoing events.")]
        public async Task<PublicDashboardViewModel> GetPublicDashboardSummaryAsync()
        {
            return await _dashboardService.GetPublicDashboardAsync();
        }
    }
}
