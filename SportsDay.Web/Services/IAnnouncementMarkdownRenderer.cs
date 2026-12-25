namespace SportsDay.Web.Services;

/// <summary>Renders announcement Markdown as safe HTML.</summary>
public interface IAnnouncementMarkdownRenderer
{
    /// <summary>Converts Markdown to HTML suitable for rendering in a public page.</summary>
    string Render(string? markdown);
}
