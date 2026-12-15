using System.Text.Json;
using System.Text.Json.Serialization;
using Markdown.Renderer;
using Mdu.Model;
using Mdu.Service.Visitors;

namespace Mdu.Service;

internal static class SiteGraph
{
    internal static void Write(HtmlRenderer renderer, IEnumerable<(MarkdownFile Page, string Url)> source, SiteTags tags)
    {
        var pages = source.ToArray();
        if (!pages.Any(item => item.Page.HasGraph)) return;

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
        renderer.WriteGraph(JsonSerializer.Serialize(nodes, GraphJson.Default.ListGraphNode));
    }
}

internal sealed record GraphNode(string Title, string Url, string[] Links, string? Section, string[] Tags);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(List<GraphNode>))]
internal partial class GraphJson : JsonSerializerContext;
