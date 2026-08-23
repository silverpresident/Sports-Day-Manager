using System.ComponentModel;
using ModelContextProtocol.Server;
using SportsDay.Lib.Enums;
using SportsDay.Lib.Models;
using SportsDay.Lib.Services.Interfaces;

namespace SportsDay.Web.McpTools
{
    [McpServerToolType]
    public class EventTemplateMcpTools
    {
        private readonly IEventTemplateService _templateService;
        private readonly McpUserContext _userContext;

        public EventTemplateMcpTools(IEventTemplateService templateService, McpUserContext userContext)
        {
            _templateService = templateService;
            _userContext = userContext;
        }

        [McpServerTool(Name = "list_event_templates")]
        [Description("Lists all active event templates.")]
        public async Task<IEnumerable<EventTemplate>> ListActiveTemplatesAsync()
        {
            return await _templateService.GetActiveAsync();
        }

        [McpServerTool(Name = "create_event_template")]
        [Description("Creates a new event template. Requires Administrator role.")]
        public async Task<EventTemplate> CreateTemplateAsync(
            string name,
            int classGroupNumber,
            DivisionType genderGroup,
            string category,
            EventType type)
        {
            if (!_userContext.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only Administrators can create event templates.");
            }

            var template = new EventTemplate
            {
                Id = Guid.NewGuid(),
                Name = name,
                ClassGroupNumber = classGroupNumber,
                GenderGroup = genderGroup,
                Category = category,
                Type = type,
                IsActive = true,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            return await _templateService.CreateAsync(template);
        }

        [McpServerTool(Name = "import_templates_to_tournament")]
        [Description("Imports active templates into a tournament as events. Requires Administrator role.")]
        public async Task<IEnumerable<Event>> ImportTemplatesAsync(Guid tournamentId)
        {
            if (!_userContext.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only Administrators can import templates.");
            }

            return await _templateService.ImportAllToTournamentAsync(tournamentId, _userContext.UserName);
        }
    }
}
