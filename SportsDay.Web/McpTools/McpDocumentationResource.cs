using ModelContextProtocol.Server;

namespace SportsDay.Web.McpTools;

/// <summary>
/// Exposes the versioned MCP tool documentation to authenticated MCP clients.
/// </summary>
[McpServerResourceType]
public sealed class McpDocumentationResource
{
    private const string DocumentationResourceName = "SportsDay.McpToolsDocumentation.md";

    /// <summary>
    /// Gets the MCP tool catalogue and authorization guidance packaged with this application version.
    /// </summary>
    [McpServerResource(
        Name = "mcp-tools-documentation",
        Title = "SportsDay MCP tools documentation",
        UriTemplate = "sportsday://documentation/mcp-tools",
        MimeType = "text/markdown")]
    public string GetMcpToolsDocumentation()
    {
        var assembly = typeof(McpDocumentationResource).Assembly;
        using var stream = assembly.GetManifestResourceStream(DocumentationResourceName)
            ?? throw new InvalidOperationException("The embedded MCP tools documentation could not be found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
