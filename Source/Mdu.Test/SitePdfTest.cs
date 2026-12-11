using System.Text;
using System.Text.RegularExpressions;
using Markdown.Document.Impl;
using Markdown.Renderer;
using Markdown.Search;
using Mdu.Commands;
using Mdu.Commands.Settings;
using Mdu.Model;
using Mdu.Service;
using Mdu.Service.Visitors;

namespace Mdu.Test;

public class SitePdfTest
{
    [Theory]
    [InlineData("slides.pdf: false")]
    [InlineData("pdf.visible: false")]
    public void PublishesDedicatedSlideDownloadWithoutAnExplicitPdfLink(string optOut)
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-slide-download-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var site = Path.Combine(root, "site");
        Directory.CreateDirectory(docs);
        try
        {
            File.WriteAllText(Path.Combine(docs, "README.md"), """
                ---
                title: Deck
                layout: slides
                ---
                # First slide

                [Jump to the second slide](#/2)

                ---

                ## SecondSlide

                > [!SPEAKER]
                > SpeakerOnlyContent
                """);
            Assert.Equal(0, Render(docs, site));
            var html = File.ReadAllText(Path.Combine(site, "index.html"));
            Assert.Matches("(?s)<div class=\"slide-controls\".*?<a class=\"slide-download\" href=\"_mdu/slides/index.pdf\" download=\"Deck.pdf\"", html);
            var pdf = File.ReadAllText(Path.Combine(site, "_mdu", "slides", "index.pdf"), Encoding.Latin1);
            Assert.Contains("/Count 2", pdf);
            Assert.Contains("/MediaBox [0 0 720 405]", pdf);
            Assert.Contains(Hex("SecondSlide"), pdf);
            Assert.DoesNotContain(Hex("SpeakerOnlyContent"), pdf);
            Assert.Contains("/Dest [", pdf);

            var source = Path.Combine(docs, "README.md");
            File.WriteAllText(source, File.ReadAllText(source).Replace("layout: slides", "layout: slides\n" + optOut, StringComparison.Ordinal));
            Assert.Equal(0, Render(docs, site));
            Assert.False(File.Exists(Path.Combine(site, "_mdu", "slides", "index.pdf")));
            Assert.DoesNotContain("Download slides as PDF", File.ReadAllText(Path.Combine(site, "index.html")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("", "Guide.md", "Guide.pdf")]
    [InlineData("", "Topic/README.md", "Topic.pdf")]
    [InlineData(":rocket: API Guide", "Guide.md", "API Guide.pdf")]
    [InlineData(":rocket:", "Topic/README.md", "Topic.pdf")]
    [InlineData(":material-home: :rocket:", "Guide.md", "Guide.pdf")]
    [InlineData("API :rocket: Guide", "Guide.md", "API Guide.pdf")]
    [InlineData("", "Topic/index.md", "Topic.pdf")]
    [InlineData(":rocket:", "Topic/index.md", "Topic.pdf")]
    public void UsesPageNamesWhenDownloadTitlesAreEmptyAndRemovesEmojiShortcodes(
        string title, string pagePath, string expectedName)
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-pdf-name-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var site = Path.Combine(root, "site");
        var page = Path.Combine(docs, pagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(page)!);
        File.WriteAllText(Path.Combine(docs, "README.md"), $"# Home\n\n[Topic](mdu:pdf?root={pagePath})");
        File.WriteAllText(page, $"---\ntitle: \"{title}\"\n---\n# Visible heading\n");
        try
        {
            Assert.Equal(0, Render(docs, site));
            var html = File.ReadAllText(Path.Combine(site, "index.html"));
            Assert.Contains($"download=\"{expectedName}\"", html);
            Assert.DoesNotContain("download=\"documentation.pdf\"", html);
            Assert.DoesNotContain("-rocket-", html);
            Assert.True(File.Exists(Path.Combine(site, ReadScopedUrl(html))));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("# SecretTitle {.pdf-hidden}\n\nHidden\n\n# Chapter\n\nBody\n", "Guide.pdf")]
    [InlineData("<!-- pdf:hidden -->\n# SecretTitle\n<!-- /pdf:hidden -->\n\nBody\n", "Guide.pdf")]
    [InlineData("# Visible Guide {#start}\n\nBody\n", "Visible Guide.pdf")]
    public void NamesDownloadsAfterTheTitleThatThePdfShows(string markdown, string expectedName)
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-pdf-hidden-name-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var site = Path.Combine(root, "site");
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs, "README.md"), "# Home\n\n[Guide](mdu:pdf?root=Guide.md)");
        File.WriteAllText(Path.Combine(docs, "Guide.md"), markdown);
        try
        {
            Assert.Equal(0, Render(docs, site));
            var html = File.ReadAllText(Path.Combine(site, "index.html"));
            // The website still shows the heading; only the PDF and its download name leave it out.
            Assert.Equal($"download=\"{expectedName}\"", Regex.Match(html, "download=\"[^\"]*\"").Value);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void RegeneratesEveryValidDownloadAndRemovesFailedOnesWhenAnExportFails()
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-pdf-failure-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var output = Path.Combine(root, "site", "documentation.pdf");
        Directory.CreateDirectory(Path.Combine(docs, "Topic"));
        var home = Path.Combine(docs, "README.md");
        var topicPage = Path.Combine(docs, "Topic", "README.md");
        var broken = Path.Combine(docs, "Broken.md");
        File.WriteAllText(home, "# Home\n\n[All](mdu:pdf) [Topic](mdu:pdf?root=Topic/README.md)");
        File.WriteAllText(topicPage, "# Topic\n\nTopicSecret");
        File.WriteAllText(broken, "# Broken\n\nFine");
        var builder = new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader()));
        var command = new PdfCommand(builder, new PdfRenderer(new HtmlRenderer()));
        int Update() => command.WriteSitePdfIfLinked(docs, output,
            builder.CreateGraph(new RenderCommandSettings { RootPath = docs }), reuseUnchanged: true);
        try
        {
            Assert.Equal(0, Update());
            var topic = Assert.Single(command.GeneratedSitePdfPaths.Where(path => path != output));

            File.WriteAllText(broken, "# Broken\n\n<!-- pdf:hidden -->\nUnclosed");
            File.WriteAllText(topicPage, "# Topic\n\n## Internal {.pdf-hidden}\n\nTopicSecret");
            Assert.Equal(1, Update());
            Assert.False(File.Exists(output));
            Assert.DoesNotContain(Hex("TopicSecret"), File.ReadAllText(topic, Encoding.Latin1));

            File.WriteAllText(broken, "# Broken\n\nFixed");
            File.WriteAllText(home, "# Home\n\nHomeSecret\n\n[All](mdu:pdf)");
            Assert.Equal(0, Update());
            Assert.Contains(Hex("HomeSecret"), File.ReadAllText(output, Encoding.Latin1));

            File.WriteAllText(home, "# Home\n\n## Internal {.pdf-hidden}\n\nHomeSecret\n\n[All](mdu:pdf) [Broken](mdu:pdf?root=Missing.md)");
            Assert.Equal(1, Update());
            Assert.DoesNotContain(Hex("HomeSecret"), File.ReadAllText(output, Encoding.Latin1));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ReusesOnlyUnchangedExistingPdfsDuringIncrementalUpdates()
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-incremental-pdf-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var output = Path.Combine(root, "site", "documentation.pdf");
        Directory.CreateDirectory(Path.Combine(docs, "Topic"));
        var home = Path.Combine(docs, "README.md");
        var detail = Path.Combine(docs, "Topic", "Details.md");
        File.WriteAllText(home, "# Home\n\n[All](mdu:pdf) [Topic](mdu:pdf?root=Topic/README.md)");
        File.WriteAllText(Path.Combine(docs, "Topic", "README.md"), "# Topic");
        File.WriteAllText(detail, "# Details\n\nBefore");
        var builder = new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader()));
        var command = new PdfCommand(builder, new PdfRenderer(new HtmlRenderer()));
        var sentinel = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        void Update(bool reuse = true)
        {
            var graph = builder.CreateGraph(new RenderCommandSettings { RootPath = docs });
            Assert.Equal(0, command.WriteSitePdfIfLinked(docs, output, graph, reuseUnchanged: reuse));
        }
        try
        {
            Update(reuse: false);
            var topic = Assert.Single(command.GeneratedSitePdfPaths.Where(path => path != output));
            File.SetLastWriteTimeUtc(output, sentinel);
            File.SetLastWriteTimeUtc(topic, sentinel);
            Update();
            Assert.Equal(sentinel, File.GetLastWriteTimeUtc(output));
            Assert.Equal(sentinel, File.GetLastWriteTimeUtc(topic));

            File.AppendAllText(home, "\n\nUnrelated change");
            Update();
            Assert.NotEqual(sentinel, File.GetLastWriteTimeUtc(output));
            Assert.Equal(sentinel, File.GetLastWriteTimeUtc(topic));

            File.WriteAllText(detail, "# Details\n\nAfter");
            Update();
            Assert.NotEqual(sentinel, File.GetLastWriteTimeUtc(topic));
            Assert.Contains(Hex("After"), File.ReadAllText(topic, Encoding.Latin1));

            File.SetLastWriteTimeUtc(topic, sentinel);
            File.WriteAllText(detail, "---\npdf.visible: false\n---\n# Details\n\nAfter");
            Update();
            Assert.NotEqual(sentinel, File.GetLastWriteTimeUtc(topic));
            Assert.DoesNotContain(Hex("After"), File.ReadAllText(topic, Encoding.Latin1));

            File.Delete(topic);
            Update();
            Assert.True(File.Exists(topic));
            File.SetLastWriteTimeUtc(topic, sentinel);
            Update(reuse: false);
            Assert.NotEqual(sentinel, File.GetLastWriteTimeUtc(topic));

            File.WriteAllText(home, "# Home");
            Update();
            Assert.Empty(command.GeneratedSitePdfPaths);
            Assert.False(File.Exists(output));
            Assert.False(File.Exists(topic));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("mdu:pdf?root=README.md", true)]
    [InlineData("mdu:pdf", false)]
    public void GeneratesPdfsRequestedOnlyByOpenApiDescriptions(string url, bool scoped)
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-openapi-pdf-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var site = Path.Combine(root, "site");
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs, "README.md"), "# API\n\n```openapi\n./api.yaml\n```");
        File.WriteAllText(Path.Combine(docs, "api.yaml"), $$"""
            openapi: 3.0.3
            info:
              title: Example API
              version: 1.0.0
              description: "[Download this API]({{url}})"
            paths: {}
            """);
        try
        {
            Assert.Equal(0, Render(docs, site));
            var html = File.ReadAllText(Path.Combine(site, "index.html"));
            var destination = scoped ? ReadScopedUrl(html) : "documentation.pdf";
            Assert.NotEmpty(destination);
            Assert.Contains($"href=\"{destination}\"", html);
            Assert.Contains($"download=\"{(scoped ? "API" : "documentation")}.pdf\"", html);
            Assert.True(File.Exists(Path.Combine(site, destination)));
            Assert.Single(Directory.GetFiles(site, "*.pdf", SearchOption.AllDirectories));
            Assert.DoesNotContain("href=\"mdu:pdf", html);

            var builder = new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader()));
            var command = new PdfCommand(builder, new PdfRenderer(new HtmlRenderer()));
            var output = Path.Combine(site, "documentation.pdf");
            Assert.Equal(0, command.WriteSitePdfIfLinked(docs, output,
                builder.CreateGraph(new RenderCommandSettings { RootPath = docs })));
            var spec = File.ReadAllText(Path.Combine(docs, "api.yaml"));
            File.WriteAllText(Path.Combine(docs, "api.yaml"), spec.Replace("Example API", "Updated API"));
            Assert.Equal(0, command.WriteSitePdfIfLinked(docs, output,
                builder.CreateGraph(new RenderCommandSettings { RootPath = docs }), reuseUnchanged: true));
            Assert.Contains(Hex("Updated API"), File.ReadAllText(Path.Combine(site, destination), Encoding.Latin1));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void RetainsNewlyGeneratedPdfsWhenOutputPathUsesMixedSeparators()
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-mixed-pdf-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "README.md"), "# Home\n\n[PDF](mdu:pdf?root=README.md)");
        try
        {
            var builder = new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader()));
            var command = new PdfCommand(builder, new PdfRenderer(new HtmlRenderer()));
            var graph = builder.CreateGraph(new RenderCommandSettings { RootPath = root });
            var output = root + Path.DirectorySeparatorChar + "site/../site/documentation.pdf";
            Assert.Equal(0, command.WriteSitePdfIfLinked(root, output, graph));
            var generated = Assert.Single(command.GeneratedSitePdfPaths);
            Assert.Equal(Path.GetFullPath(generated), generated);
            Assert.True(File.Exists(generated));
            Assert.Equal(0, command.WriteSitePdfIfLinked(root, output, graph));
            Assert.True(File.Exists(generated));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void RendersDistinctSubtreesAndRemovesObsoleteExportsAcrossRuns()
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-site-pdf-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        var output = Path.Combine(root, "site");
        Directory.CreateDirectory(Path.Combine(docs, "Topic A"));
        Directory.CreateDirectory(Path.Combine(docs, "Other"));
        var home = Path.Combine(docs, "README.md");
        var topic = Path.Combine(docs, "Topic A", "README.md");
        File.WriteAllText(home, "# Home\n\n[All](mdu:pdf)\n\n[Topic](mdu:pdf?root=Topic%20A/README.md)");
        File.WriteAllText(topic, "# Selected\n\n[Self](mdu:pdf?root=README.md)\n\n[Other](mdu:pdf?root=../Other/README.md)");
        File.WriteAllText(Path.Combine(docs, "Topic A", "Details.md"), "# Details\n");
        File.WriteAllText(Path.Combine(docs, "Other", "README.md"), "# Unrelated\n");
        try
        {
            Assert.Equal(0, Render(docs, output));
            Assert.True(File.Exists(Path.Combine(output, "documentation.pdf")));
            var generated = Directory.GetFiles(Path.Combine(output, "_mdu-pdf"), "*.pdf");
            Assert.Equal(2, generated.Length);
            var topicUrl = ReadScopedUrl(File.ReadAllText(Path.Combine(output, "index.html")));
            var topicPdf = File.ReadAllText(Path.Combine(output, topicUrl), Encoding.Latin1);
            Assert.Contains(Hex("Selected"), topicPdf);
            Assert.Contains(Hex("Details"), topicPdf);
            Assert.DoesNotContain(Hex("Unrelated"), topicPdf);
            Assert.DoesNotContain(Hex("Home"), topicPdf);
            var topicHtml = File.ReadAllText(Path.Combine(output, "Topic A", "index.html"));
            Assert.Contains($"href=\"../{topicUrl}\"", topicHtml);
            Assert.Contains("download=\"Selected.pdf\"", topicHtml);

            File.WriteAllText(home, "# Home\n\n[Topic](mdu:pdf?root=Topic%20A/README.md)");
            File.WriteAllText(topic, "# Selected\n\nUpdated");
            Assert.Equal(0, Render(docs, output));
            Assert.False(File.Exists(Path.Combine(output, "documentation.pdf")));
            Assert.Single(Directory.GetFiles(Path.Combine(output, "_mdu-pdf"), "*.pdf"));
            Assert.Contains(Hex("Updated"), File.ReadAllText(Path.Combine(output, topicUrl), Encoding.Latin1));

            File.WriteAllText(home, "# Home");
            Assert.Equal(0, Render(docs, output));
            Assert.Empty(Directory.GetFiles(Path.Combine(output, "_mdu-pdf"), "*.pdf"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("mdu:pdf?root=Missing.md")]
    [InlineData("mdu:pdf?root=../../Outside.md")]
    [InlineData("mdu:pdf?root=")]
    public void InvalidLinkedRootFailsSiteRendering(string link)
    {
        var root = Path.Combine(Path.GetTempPath(), $"mdu-site-pdf-invalid-{Guid.NewGuid():N}");
        var docs = Path.Combine(root, "docs");
        Directory.CreateDirectory(docs);
        File.WriteAllText(Path.Combine(docs, "README.md"), $"# Home\n\n[PDF]({link})");
        try
        {
            Assert.Equal(1, Render(docs, Path.Combine(root, "site")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static int Render(string docs, string output) =>
        new RenderCommand(new GraphBuilder(new DataPreparationVisitor(new MarkdownDocumentReader())),
            new CountNodesVisitor<MarkdownFile>(), new HtmlRenderer(), new SearchIndexBuilder())
            .Execute(new RenderCommandSettings { RootPath = docs, OutputPath = output });

    private static string ReadScopedUrl(string html) =>
        Regex.Match(html, "href=\"(?<url>_mdu-pdf/[a-f0-9]+\\.pdf)\"").Groups["url"].Value;

    private static string Hex(string text) => Convert.ToHexString(Encoding.Latin1.GetBytes(text));
}
