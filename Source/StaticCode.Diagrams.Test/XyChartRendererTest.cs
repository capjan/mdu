using System.Xml.Linq;

namespace StaticCode.Diagrams.Test;

public class XyChartRendererTest
{
    [Theory]
    [InlineData("xychart")]
    [InlineData("xychart-beta")]
    public void RendersBarsAndLinesWithAxes(string header)
    {
        var svg = XElement.Parse(MermaidRenderer.RenderSvg($"""
            %% Measurements
            {header}
                title "Plan & actual"
                x-axis "Sprint" ["Sprint 1", "Sprint 2"]
                y-axis 0 --> 20
                bar [6, 14]
                line [12, 9.5]
            """));
        var ns = svg.Name.Namespace;

        Assert.Equal("Plan & actual", (string?)svg.Attribute("aria-label"));
        Assert.Equal(2, svg.Elements(ns + "rect").Count());
        Assert.Single(svg.Elements(ns + "path"));
        Assert.Equal(2, svg.Elements(ns + "circle").Count());
        Assert.Equal("Sprint 1 · 6", (string?)svg.Elements(ns + "rect").First().Attribute("data-tooltip"));
        Assert.Equal("Sprint 2 · 9.5", (string?)svg.Elements(ns + "circle").Last().Attribute("data-tooltip"));
        Assert.Contains(svg.Elements(ns + "text"), label => label.Value == "Sprint 2");
        Assert.Contains(svg.Elements(ns + "text"), label => label.Value == "20");
    }

    [Fact]
    public void DrawsBarsBehindLinesAndKeepsSourceSeriesNumbers()
    {
        var svg = MermaidRenderer.RenderSvg("""
            xychart
                line [5]
                bar [10]
                click s1p1 href "Line.md"
            """);

        Assert.True(svg.IndexOf("diagram-xy-bar", StringComparison.Ordinal) <
            svg.IndexOf("diagram-xy-line", StringComparison.Ordinal));
        Assert.Contains("href=\"Line.html\"", svg);
        Assert.Contains("diagram-xy-point diagram-xy-series-0", svg);
    }

    [Fact]
    public void LinksBarsAndLinePointsWithoutAllowingScriptUrls()
    {
        var svg = XElement.Parse(MermaidRenderer.RenderSvg("""
            xychart
                bar [3, 5]
                line [6, 8]
                click s1p2 href "Guide.md#details"
                click s2p1 href "https://example.com/report"
                click s2p2 href "javascript:alert(1)"
            """));
        var ns = svg.Name.Namespace;
        var links = svg.Elements(ns + "a").ToArray();

        Assert.Equal("group", (string?)svg.Attribute("role"));
        Assert.Equal(["Guide.html#details", "https://example.com/report"], links.Select(link => (string?)link.Attribute("href")));
        Assert.Equal("2 · 5", (string?)links[0].Attribute("data-tooltip"));
        Assert.NotNull(links[1].Element(ns + "circle"));
    }

    [Fact]
    public void RendersNumericAxesAndSignedValues()
    {
        var svg = MermaidRenderer.RenderSvg("""
            xychart
                x-axis Day 1 --> 3
                y-axis "Change" -5 --> 5
                bar [-2.5, 0, +3]
                line [-.5, 0, 3.5]
            """);

        Assert.Contains(">-5</text>", svg);
        Assert.Contains(">Day</text>", svg);
        Assert.Contains("data-tooltip=\"1 · -2.5\"", svg);
    }

    [Theory]
    [InlineData("xychart\nbar [1, nope]", 2)]
    [InlineData("xychart\ny-axis 5 --> 0\nline [1]", 2)]
    [InlineData("xychart horizontal\nline [1]", 1)]
    [InlineData("xychart\nline [1]\nclick s1p2 href Guide.md", 3)]
    [InlineData("xychart\nx-axis [Jan, Feb\nbar [1]", 2)]
    [InlineData("xychart\ny-axis \"Change\" garbage\nline [1]", 2)]
    [InlineData("xychart\ny-axis 0 --> 10\nline [20, 50]", 3)]
    public void ReportsUnsupportedOrInvalidSyntax(string source, int line)
    {
        Assert.Equal(line, Assert.Throws<DiagramSyntaxException>(() => MermaidRenderer.RenderSvg(source)).Line);
    }
}
