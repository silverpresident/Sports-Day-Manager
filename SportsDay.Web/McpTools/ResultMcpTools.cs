using System.ComponentModel;
using Microsoft.AspNetCore.SignalR;
using ModelContextProtocol.Server;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;
using SportsDay.Web.Hubs;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class ResultMcpTools
    {
        private readonly IResultService _resultService;
        private readonly McpUserContext _userContext;
        private readonly McpAuthorizationService _authorizationService;
        private readonly IHubContext<SportsHub> _hubContext;

        public ResultMcpTools(
            IResultService resultService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService,
            IHubContext<SportsHub> hubContext)
        {
            _resultService = resultService;
            _userContext = userContext;
            _authorizationService = authorizationService;
            _hubContext = hubContext;
        }

        [McpServerTool(Name = "list_all_results")]
        [Description("Gets all results for the active tournament.")]
        public async Task<IEnumerable<ResultViewModel>> GetAllResultsAsync()
        {
            return await _resultService.GetAllResultsAsync();
        }

        [McpServerTool(Name = "get_results_by_event")]
        [Description("Gets results for a specific event by Event ID.")]
        public async Task<IEnumerable<ResultViewModel>> GetResultsByEventAsync(Guid eventId)
        {
            return await _resultService.GetResultsByEventAsync(eventId);
        }

        [McpServerTool(Name = "get_results_by_house")]
        [Description("Gets results for a specific house by House ID.")]
        public async Task<IEnumerable<ResultViewModel>> GetResultsByHouseAsync(int houseId)
        {
            return await _resultService.GetResultsByHouseAsync(houseId);
        }

        [McpServerTool(Name = "get_top_results")]
        [Description("Gets top/podium results for active tournament.")]
        public async Task<IEnumerable<ResultViewModel>> GetTopResultsAsync(int count = 10)
        {
            return await _resultService.GetTopResultsAsync(count);
        }

        [McpServerTool(Name = "get_result_statistics")]
        [Description("Gets result statistics summary for active tournament.")]
        public async Task<ResultStatisticsViewModel> GetResultStatisticsAsync()
        {
            return await _resultService.GetResultStatisticsAsync();
        }

        [McpServerTool(Name = "update_result")]
        [Description("Updates a result, including placement, measurement, status, and publication. Points are recalculated automatically. Requires Administrator role.")]
        public async Task<McpResultResponse> UpdateResultAsync(
            Guid resultId,
            Guid participantId,
            int houseId,
            int? placement,
            decimal? speedOrDistance,
            bool isPublished,
            string? resultLabel = null)
        {
            _authorizationService.RequireAdministrator("update_result");

            var result = await _resultService.UpdateResultAsync(
                resultId,
                participantId,
                houseId,
                placement,
                speedOrDistance,
                resultLabel,
                isPublished,
                _userContext.UserName);

            var resultDisplay = result.ResultLabel
                ?? result.Placement?.ToString()
                ?? result.SpeedOrDistance?.ToString()
                ?? string.Empty;
            await _hubContext.Clients.All.SendAsync(
                "ReceiveResult",
                result.Event.Name,
                result.Participant.FullName,
                resultDisplay);

            return result.ToMcpResponse();
        }
    }
}
