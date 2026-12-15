using System.Text.Json;
using System.Text.Json.Serialization;
using Markdown.Renderer;
using Mdu.Model;
using Mdu.Service.Visitors;

namespace Mdu.Service;

internal static class SiteGraph
{
    /// <summary>Writes the site's page graph if a page shows one. Returns whether the data changed.</summary>
    internal static bool Write(HtmlRenderer renderer, IEnumerable<(MarkdownFile Page, string Url)> source, SiteTags tags)
    {
        var pages = source.ToArray();
        foreach (var (page, _) in pages)
            page.HasGraph ??= MarkdownLinks.HasGraph(MarkdigVisitor.RemoveFrontMatter(page.ReadMarkdown(), page.FrontMatter));
        if (!pages.Any(item => item.Page.HasGraph == true)) return false;

        var urls = new Dictionary<string, string>(MarkdownLinks.PathComparer);
        foreach (var (page, url) in pages)
            urls.TryAdd(page.FileInfo.FullName, url);

        var nodes = new List<GraphNode>();
        foreach (var (page, url) in pages)
        {
            page.GraphTargets ??= MarkdownLinks.PageTargets(
                MarkdigVisitor.RemoveFrontMatter(page.ReadMarkdown(), page.FrontMatter), page.FileInfo.FullName).ToArray();
            var links = page.GraphTargets.Select(target => urls.GetValueOrDefault(target))
                .OfType<string>().Where(target => target != url).Distinct().ToArray();
            var slash = url.IndexOf('/');
            var section = slash >= 0 ? Uri.UnescapeDataString(url[..slash]) : null;
            nodes.Add(new GraphNode(NavigationPage.GetTitle(page), url, links, section,
                tags.For(page).Select(tag => tag.Name).ToArray()));
        }
        return renderer.WriteGraph(JsonSerializer.Serialize(nodes, GraphJson.Default.ListGraphNode));
    }
}

internal sealed record GraphNode(string Title, string Url, string[] Links, string? Section, string[] Tags);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(List<GraphNode>))]
internal partial class GraphJson : JsonSerializerContext;
