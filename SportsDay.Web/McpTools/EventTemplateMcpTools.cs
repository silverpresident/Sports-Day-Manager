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
        private readonly McpAuthorizationService _authorizationService;

        public EventTemplateMcpTools(
            IEventTemplateService templateService,
            McpUserContext userContext,
            McpAuthorizationService authorizationService)
        {
            _templateService = templateService;
            _userContext = userContext;
            _authorizationService = authorizationService;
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
            _authorizationService.RequireAdministrator("create_event_template");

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

        [McpServerTool(Name = "update_event_template")]
        [Description("Updates an event template. Requires Administrator role.")]
        public async Task<EventTemplate> UpdateTemplateAsync(
            Guid templateId,
            string name,
            int classGroupNumber,
            DivisionType genderGroup,
            string category,
            EventType type,
            int participantMaxAge,
            int participantLimit,
            int maxParticipantsPerHouse,
            string pointSystem,
            bool isActive,
            decimal? record = null,
            string? recordHolder = null,
            int? recordSettingYear = null,
            string? recordNote = null,
            string? description = null)
        {
            _authorizationService.RequireAdministrator("update_event_template");

            var template = await _templateService.GetByIdAsync(templateId)
                ?? throw new KeyNotFoundException("Event template not found.");

            template.Name = name;
            template.ClassGroupNumber = classGroupNumber;
            template.GenderGroup = genderGroup;
            template.Category = category;
            template.Type = type;
            template.ParticipantMaxAge = participantMaxAge;
            template.ParticipantLimit = participantLimit;
            template.MaxParticipantsPerHouse = maxParticipantsPerHouse;
            template.PointSystem = pointSystem;
            template.IsActive = isActive;
            template.Record = record;
            template.RecordHolder = recordHolder;
            template.RecordSettingYear = recordSettingYear;
            template.RecordNote = recordNote;
            template.Description = description;
            template.UpdatedBy = _userContext.UserName;

            return await _templateService.UpdateAsync(template);
        }

        [McpServerTool(Name = "import_templates_to_tournament")]
        [Description("Imports active templates into a tournament as events. Requires Administrator role.")]
        public async Task<IEnumerable<Event>> ImportTemplatesAsync(Guid tournamentId)
        {
            _authorizationService.RequireAdministrator("import_templates_to_tournament");

            return await _templateService.ImportAllToTournamentAsync(tournamentId, _userContext.UserName);
        }
    }
}
