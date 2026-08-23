using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Services.Interfaces;
using SportsDay.Lib.ViewModels;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class RecordMcpTools
    {
        private readonly IRecordService _recordService;
        private readonly McpUserContext _userContext;

        public RecordMcpTools(IRecordService recordService, McpUserContext userContext)
        {
            _recordService = recordService;
            _userContext = userContext;
        }

        [McpServerTool(Name = "list_records")]
        [Description("Gets existing historical records in the active tournament.")]
        public async Task<IEnumerable<RecordViewModel>> GetExistingRecordsAsync()
        {
            return await _recordService.GetExistingRecordsAsync();
        }

        [McpServerTool(Name = "list_new_records")]
        [Description("Gets newly broken records during the active tournament.")]
        public async Task<IEnumerable<RecordViewModel>> GetNewRecordsAsync()
        {
            return await _recordService.GetNewRecordsAsync();
        }

        [McpServerTool(Name = "get_record_by_event")]
        [Description("Gets record details for a specific event by Event ID.")]
        public async Task<RecordViewModel?> GetRecordByEventAsync(Guid eventId)
        {
            return await _recordService.GetRecordByEventIdAsync(eventId);
        }
    }
}
