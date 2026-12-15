using Markdown.Document.Impl;
using Markdown.Renderer;
using Markdown.Search;
using Mdu.Commands;
using Mdu.Commands.Settings;
using Mdu.Model;
using Mdu.Service;
using Mdu.Service.Visitors;

namespace Mdu.Test;

public class SiteGraphTest
{
    [Theory]
    [InlineData("", "site")]
    [InlineData("scope: local", "local")]
    [InlineData("scope: invalid", null)]
    public void GraphIsOptInAndIncludesOnlyPageConnections(string options, string? scope)
    {
        using var root = new TemporaryDirectory();
        var output = Path.Combine(root.Path, "out");
        File.WriteAllText(Path.Combine(root.Path, "README.md"), "# Home\n");
        File.WriteAllText(Path.Combine(root.Path, "Other.md"), "---\ntags: [Demo]\n---\n\n# Other\n");
        var folder = Directory.CreateDirectory(Path.Combine(root.Path, "Guide")).FullName;
        var nested = Directory.CreateDirectory(Path.Combine(folder, "Details")).FullName;
        File.WriteAllText(Path.Combine(nested, "README.md"), "# Details\n");
        File.WriteAllText(Path.Combine(folder, "README.md"),
            $"# Guide\n\n```graph\n{options}\n```\n\n[home](../README.md#top) [again](../README.md) " +
            "[self](README.md) ![image](../Other.md) [web](https://example.org) `[code](../Other.md)`");
        var command = new RenderCommand(
            new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader())),
            new CountNodesVisitor<MarkdownFile>(), new HtmlRenderer(), new SearchIndexBuilder());
        Assert.Equal(0, command.Execute(new RenderCommandSettings
        {
            RootPath = root.Path, OutputPath = output, SearchPattern = "*.md"
        }));
        var html = File.ReadAllText(Path.Combine(output, "Guide", "index.html"));
        Assert.DoesNotContain("page-graph.js", File.ReadAllText(Path.Combine(output, "index.html")));
        if (scope is null)
        {
            Assert.DoesNotContain("page-graph.js", html);
            Assert.Contains(options, html);
            Assert.False(File.Exists(Path.Combine(output, "_mdu", "graph.js")));
            return;
        }
        Assert.Contains($"data-scope=\"{scope}\"", html);
        Assert.Contains("../_mdu/js/page-graph.js", html);
        Assert.Contains("class=\"graph-corner\" role=\"group\" aria-label=\"Display\"", html);
        Assert.Contains("class=\"graph-depth graph-float\" aria-label=\"Switch to 2D\" title=\"Lay the graph flat\">2D<", html);
        Assert.Contains("aria-label=\"Back to previous graph view\"", html);
        Assert.Contains("class=\"graph-pan\" aria-pressed=\"false\"", html);
        Assert.Contains("class=\"graph-count\" aria-hidden=\"true\"", html);
        Assert.Contains("class=\"graph-hint\"", html);
        Assert.Contains("aria-label=\"Enter fullscreen\"", html);
        Assert.Contains("role=\"group\" aria-label=\"Page groups\"", html);
        var data = File.ReadAllText(Path.Combine(output, "_mdu", "graph.js"));
        Assert.Contains("\"url\":\"Guide/index.html\",\"links\":[\"index.html\"],\"section\":\"Guide\"", data);
        Assert.Contains("\"url\":\"Guide/Details/index.html\",\"links\":[],\"section\":\"Guide\"", data);
        Assert.Contains("\"url\":\"Other.html\",\"links\":[],\"section\":null,\"tags\":[\"Demo\"]", data);
        Assert.Contains("class=\"graph-picker graph-tag\" data-label=\"Show pages with tag\"", html);
        Assert.Contains("class=\"graph-picker graph-page\" data-label=\"Explore page\"", html);
        Assert.Contains("class=\"graph-scope\" aria-label=\"Pages shown\"", html);
    }

    [Theory]
    [InlineData("> ```graph\n> ```\n")]
    [InlineData("10. List\n\n    ```graph\n    ```\n")]
    public void GraphInABlockquoteOrListGetsItsData(string block)
    {
        using var root = new TemporaryDirectory();
        var output = Path.Combine(root.Path, "out");
        File.WriteAllText(Path.Combine(root.Path, "README.md"), "# Home\n\n" + block);
        var command = new RenderCommand(
            new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader())),
            new CountNodesVisitor<MarkdownFile>(), new HtmlRenderer(), new SearchIndexBuilder());
        Assert.Equal(0, command.Execute(new RenderCommandSettings
        {
            RootPath = root.Path, OutputPath = output, SearchPattern = "*.md"
        }));
        Assert.Contains("class=\"page-graph\"", File.ReadAllText(Path.Combine(output, "index.html")));
        Assert.True(File.Exists(Path.Combine(output, "_mdu", "graph.js")));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory().FullName;
        public void Dispose() => Directory.Delete(Path, true);
    }
}
