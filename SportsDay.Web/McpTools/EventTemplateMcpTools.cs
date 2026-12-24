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

        [McpServerTool(Name = "list_all_event_templates")]
        [Description("Lists active and inactive event templates. Requires Administrator role.")]
        public async Task<IEnumerable<EventTemplate>> ListAllTemplatesAsync()
        {
            _authorizationService.RequireAdministrator("list_all_event_templates");
            return await _templateService.GetAllAsync();
        }

        [McpServerTool(Name = "get_event_template_by_id")]
        [Description("Gets an event template by ID.")]
        public async Task<EventTemplate?> GetTemplateByIdAsync(Guid templateId) => await _templateService.GetByIdAsync(templateId);

        [McpServerTool(Name = "get_event_templates_by_class_group")]
        [Description("Lists active templates for a class group.")]
        public async Task<IEnumerable<EventTemplate>> GetTemplatesByClassGroupAsync(EventClass classGroup) =>
            await _templateService.GetByClassGroupAsync(classGroup);

        [McpServerTool(Name = "get_event_templates_by_gender_group")]
        [Description("Lists active templates for a gender group.")]
        public async Task<IEnumerable<EventTemplate>> GetTemplatesByGenderGroupAsync(DivisionType genderGroup) =>
            await _templateService.GetByGenderGroupAsync(genderGroup);

        [McpServerTool(Name = "get_event_templates_by_category")]
        [Description("Lists active templates for a category.")]
        public async Task<IEnumerable<EventTemplate>> GetTemplatesByCategoryAsync(string category) =>
            await _templateService.GetByCategoryAsync(category);

        [McpServerTool(Name = "create_event_template")]
        [Description("Creates a new event template. Requires Administrator role.")]
        public async Task<EventTemplate> CreateTemplateAsync(
            string name,
            int classGroupNumber,
            DivisionType genderGroup,
            string category,
            EventType type,
            int participantMaxAge = 0,
            int participantLimit = 0,
            int maxParticipantsPerHouse = 0,
            string pointSystem = "9,7,6,5,4,3,2,1",
            decimal? record = null,
            string? recordHolder = null,
            int? recordSettingYear = null,
            string? recordNote = null,
            string? description = null,
            bool isActive = true)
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
                ParticipantMaxAge = participantMaxAge,
                ParticipantLimit = participantLimit,
                MaxParticipantsPerHouse = maxParticipantsPerHouse,
                PointSystem = pointSystem,
                Record = record,
                RecordHolder = recordHolder,
                RecordSettingYear = recordSettingYear,
                RecordNote = recordNote,
                Description = description,
                IsActive = isActive,
                CreatedBy = _userContext.UserName,
                CreatedAt = DateTime.Now
            };

            return await _templateService.CreateAsync(template);
        }

        [McpServerTool(Name = "delete_event_template")]
        [Description("Deletes an event template. Requires Administrator role.")]
        public async Task<string> DeleteTemplateAsync(Guid templateId)
        {
            _authorizationService.RequireAdministrator("delete_event_template");
            if (!await _templateService.DeleteAsync(templateId))
            {
                throw new KeyNotFoundException("Event template not found.");
            }

            return $"Event template {templateId} deleted.";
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

        [McpServerTool(Name = "import_selected_templates_to_tournament")]
        [Description("Imports selected templates into a tournament as events. Requires Administrator role.")]
        public async Task<IEnumerable<Event>> ImportSelectedTemplatesAsync(Guid tournamentId, IEnumerable<Guid> templateIds)
        {
            _authorizationService.RequireAdministrator("import_selected_templates_to_tournament");
            return await _templateService.ImportToTournamentAsync(templateIds, tournamentId, _userContext.UserName);
        }
    }
}
