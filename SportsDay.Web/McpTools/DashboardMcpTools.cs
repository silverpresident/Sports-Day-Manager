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

        public DashboardMcpTools(IDashboardService dashboardService, McpUserContext userContext)
        {
            _dashboardService = dashboardService;
            _userContext = userContext;
        }

        [McpServerTool(Name = "get_admin_dashboard_summary")]
        [Description("Gets admin dashboard summary including tournament status and key metrics.")]
        public async Task<AdminDashboardViewModel> GetAdminDashboardSummaryAsync()
        {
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
