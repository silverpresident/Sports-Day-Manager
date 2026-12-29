using System.ComponentModel;
using ModelContextProtocol.Server;

namespace SportsDay.Web.McpTools;

/// <summary>
/// MCP prompts that help users prepare point-standings announcements.
/// </summary>
[McpServerPromptType]
public sealed class PointStandingsAnnouncementMcpPrompts
{
    /// <summary>
    /// Provides the workflow for preparing a current point-standings announcement.
    /// </summary>
    [McpServerPrompt(Name = "create_point_standings_announcement")]
    [Description("Prepares a current point-standings announcement with scored and completed event totals.")]
    public static string CreatePointStandingsAnnouncement(
        [Description("Optional wording, audience, or publication instructions for the announcement.")]
        string? additionalInstructions = null)
    {
        var additionalInstructionsSection = string.IsNullOrWhiteSpace(additionalInstructions)
            ? string.Empty
            : $"\nAdditional instructions from the user: {additionalInstructions}\n";

        return $$"""
            Create a point-standings announcement using live SportsDay data.

            First call `get_active_tournament`. If there is no active tournament, explain that an announcement cannot be prepared and stop.

            Then call `list_active_tournament_events` without filters and `get_house_rankings`. Calculate and state:
            - the number of scored events: events whose status is `Scored`;
            - the number of completed events: events whose status is either `Completed` or `Scored`; and
            - the current house standings, ordered by rank, including each house name and total points.

            Draft a concise, upbeat Markdown announcement headed `## Current Point Standings`. Name the active tournament and include a clear progress sentence in the form: `{scored} events scored; {completed} events completed.` Do not invent standings, event totals, or ranks. If no results or rankings are available, say so plainly while still reporting the event totals.

            Present the draft for review first. Do not call `create_announcement` unless the user explicitly asks to publish it. When publishing is requested, use the active tournament ID, the approved Markdown body, and an appropriate priority (normally `Info`).
            {{additionalInstructionsSection}}
            """;
    }
}
