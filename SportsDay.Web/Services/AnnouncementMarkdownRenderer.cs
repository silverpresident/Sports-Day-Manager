using Markdig;
using System.Text.RegularExpressions;

namespace SportsDay.Web.Services;

/// <summary>Provides a single, sanitised Markdown rendering path for announcements.</summary>
public sealed class AnnouncementMarkdownRenderer : IAnnouncementMarkdownRenderer
{
    private readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .UseBootstrap()
        .UseEmojiAndSmiley()
        .DisableHtml()
        .Build();

    private static readonly Regex UnsafeUriAttribute = new(
        "(?i)\\b(href|src)\\s*=\\s*([\\\"'])\\s*(?:javascript|data)\\s*:[^\\\"']*\\2",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <inheritdoc />
    public string Render(string? markdown)
    {
        var html = Markdown.ToHtml(markdown ?? string.Empty, _pipeline);
        return UnsafeUriAttribute.Replace(html, "$1=\"#\"");
    }
}
