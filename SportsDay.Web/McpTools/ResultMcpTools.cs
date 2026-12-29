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

        [McpServerTool(Name = "get_result_by_id")]
        [Description("Gets a result by ID.")]
        public async Task<ResultViewModel?> GetResultByIdAsync(Guid resultId)
        {
            return await _resultService.GetResultByIdAsync(resultId);
        }

        [McpServerTool(Name = "create_result")]
        [Description("Records a result for an event participant. Requires Administrator role.")]
        public async Task<McpResultResponse> CreateResultAsync(Guid eventId, Guid participantId, int? placement,
            decimal? speedOrDistance, bool isPublished, 
            [Description("Null or status 'DQ' for disqualified, 'DNS' for did not start, 'DNF'  for did not finish")] string? resultLabel = null)
        {
            _authorizationService.RequireAdministrator("create_result");
            return (await _resultService.CreateResultAsync(eventId, participantId, placement, speedOrDistance,
                resultLabel, isPublished, _userContext.UserName)).ToMcpResponse();
        }

        [McpServerTool(Name = "delete_result")]
        [Description("Deletes a result by ID. Requires Administrator role.")]
        public async Task<string> DeleteResultAsync(Guid resultId)
        {
            _authorizationService.RequireAdministrator("delete_result");
            await _resultService.DeleteResultAsync(resultId);
            return $"Result {resultId} deleted.";
        }

        [McpServerTool(Name = "publish_event_results")]
        [Description("Publishes or unpublishes every result for an event, marking the event Scored or Completed respectively. Requires Administrator role.")]
        public async Task<string> PublishEventResultsAsync(Guid eventId, bool isPublished = true)
        {
            _authorizationService.RequireAdministrator("publish_event_results");
            await _resultService.SetEventResultsPublicationAsync(eventId, isPublished, _userContext.UserName);
            return $"Results for event {eventId} are {(isPublished ? "published" : "unpublished")}.";
        }

        [McpServerTool(Name = "score_event")]
        [Description("Scores multiple existing registrations in one call. Requires Administrator role.")]
        public async Task<IEnumerable<McpResultResponse>> ScoreEventAsync(Guid eventId, IEnumerable<ResultUpdateRequest> results)
        {
            _authorizationService.RequireAdministrator("score_event");
            return (await _resultService.UpdateEventResultsAsync(eventId, results, _userContext.UserName))
                .Select(result => result.ToMcpResponse())
                .ToList();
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
            [Description("Null or status 'DQ' for disqualified, 'DNS' for did not start, 'DNF'  for did not finish")] 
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
