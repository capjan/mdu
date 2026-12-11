using AngleSharp.Html.Parser;
using System.Text;
using Markdown.Renderer.Res.Model;

namespace Markdown.Renderer.Test;

public class SlidesTest
{
    private const string Markdown = """
        # First

        ```markdown

        ---

        > [!SPEAKER]
        > This is literal code.
        ```

        > [!SPEAKER]
        > **Private to the presenter view**
        >
        > - Point
        >   - Nested point

        ---

        ## Second

        Still the second slide
        ***
        After the horizontal rule

        > A quote
        >
        > ---
        >
        > Still a quote
        """;

    [Fact]
    public async Task SplitsTopLevelSeparatorsAndRendersMarkdownNotesSeparately()
    {
        using var output = new StringWriter();
        await new HtmlRenderer().WriteHtml(output, "Slides", "", 0, Markdown, "", slides: new Slides(1920, 1080));
        var page = new HtmlParser().ParseDocument(output.ToString());

        var slides = page.QuerySelectorAll(".deck-slide");
        Assert.Equal(2, slides.Length);
        Assert.False(slides[0].HasAttribute("hidden"));
        Assert.True(slides[1].HasAttribute("hidden"));
        Assert.Contains("This is literal code.", slides[0].TextContent);
        Assert.DoesNotContain("Private to the presenter view", slides[0].TextContent);
        Assert.Equal(2, slides[1].QuerySelectorAll("hr").Length);
        Assert.Equal("Private to the presenter view", page.QuerySelector(".slide-notes strong")?.TextContent);
        Assert.Equal("Nested point", page.QuerySelector(".slide-notes ul ul li")?.TextContent.Trim());
        Assert.True(page.QuerySelector(".slide-notes")?.HasAttribute("hidden"));
        Assert.NotNull(page.QuerySelector("meta[http-equiv='Content-Security-Policy']"));
    }

    [Fact]
    public void RemovesOnlySpeakerNotesFromSearchAndOrdinaryPdfMarkdown()
    {
        var visible = Slides.RemoveNotes(Markdown);
        Assert.DoesNotContain("Private to the presenter view", visible);
        Assert.DoesNotContain("Nested point", visible);
        Assert.Contains("This is literal code.", visible);
        Assert.Contains("## Second", visible);
        Assert.Contains("> Still a quote", visible);
    }

    [Fact]
    public async Task StartsWithTheEntireControlsBarHiddenWhenDisabled()
    {
        var slides = Slides.ReadFrontMatter("layout: slides\nslides.progress: false");
        Assert.NotNull(slides);
        using var output = new StringWriter();
        await new HtmlRenderer().WriteHtml(output, "Slides", "", 0, Markdown, "", slides: slides);
        var page = new HtmlParser().ParseDocument(output.ToString());

        var controls = Assert.Single(page.QuerySelectorAll(".slide-controls[hidden]"));
        Assert.NotNull(controls.QuerySelector("progress"));
        Assert.NotNull(controls.QuerySelector("button[data-action=controls]"));
        Assert.Equal("1 / 2", controls.QuerySelector(".slide-count")?.TextContent);
    }

    [Fact]
    public async Task HidesOnlyTheSlideLogoWhenDisabled()
    {
        var directory = Directory.CreateTempSubdirectory("mdu-slide-logo-");
        var renderer = new HtmlRenderer();
        try
        {
            renderer.PrepareBasePath(directory.FullName, new SiteConfiguration { LogoLight = "logo.svg" });
            var slides = Slides.ReadFrontMatter("layout: slides\nslides.logo: false");
            using var output = new StringWriter();
            await renderer.WriteHtml(output, "Slides", "", 0, "# Test", "", slides: slides);
            var html = new HtmlParser().ParseDocument(output.ToString());
            Assert.NotNull(html.QuerySelector(".site-brand img"));
            Assert.Null(html.QuerySelector(".slide-logo"));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task KeepsNoteOnlyFootnotesOutOfAudienceSlidesAndPdf()
    {
        const string markdown = """
            # First

            > [!SPEAKER]
            > Notes[^secret].

            [^secret]: SpeakerOnlyFootnote

            ---

            # Second
            """;
        var renderer = new HtmlRenderer();
        var slides = new Slides(1920, 1080);
        using var html = new StringWriter();
        await renderer.WriteHtml(html, "Slides", "", 0, markdown, "", slides: slides);
        var page = new HtmlParser().ParseDocument(html.ToString());
        Assert.All(page.QuerySelectorAll(".deck-slide"), slide => Assert.DoesNotContain("SpeakerOnlyFootnote", slide.TextContent));
        Assert.Contains("SpeakerOnlyFootnote", page.QuerySelector(".slide-notes")?.TextContent);

        using var output = new MemoryStream();
        new PdfRenderer(renderer).WriteSlidePdf(output, new PdfSourceSection("Slides", "Slides.html", markdown), slides);
        var pdf = Encoding.Latin1.GetString(output.ToArray());
        Assert.DoesNotContain(Convert.ToHexString(Encoding.ASCII.GetBytes("SpeakerOnlyFootnote")), pdf);
        Assert.Contains("/Count 2", pdf);
    }

    [Fact]
    public void KeepsNumberedPdfDestinationsWhenAnEntireSlideIsHidden()
    {
        const string markdown = """
            # First

            [Jump to the third slide](#/3)

            ---

            <!-- pdf:hidden -->
            HiddenMiddleSlide
            <!-- /pdf:hidden -->

            ---

            # ThirdSlide
            """;
        using var output = new MemoryStream();
        new PdfRenderer(new HtmlRenderer()).WriteSlidePdf(output, new PdfSourceSection("Slides", "Slides.html", markdown),
            new Slides(1600, 1200));
        var pdf = Encoding.Latin1.GetString(output.ToArray());
        Assert.Contains("/MediaBox [0 0 720 540]", pdf);
        Assert.Contains("/Count 3", pdf);
        Assert.Contains(Convert.ToHexString(Encoding.ASCII.GetBytes("ThirdSlide")), pdf);
        Assert.DoesNotContain(Convert.ToHexString(Encoding.ASCII.GetBytes("HiddenMiddleSlide")), pdf);
        Assert.Contains("/Dest [", pdf);
    }

    [Fact]
    public void ReadsCanvasDimensionsOnlyForSlidePages()
    {
        Assert.Null(Slides.ReadFrontMatter("layout: dashboard"));
        Assert.Equal(new Slides(1920, 1080), Slides.ReadFrontMatter("layout: slides"));
        Assert.Equal(new Slides(1280, 720), Slides.ReadFrontMatter("""
            layout: slides
            slides:
              width: 1280
              height: 720
            """));
        Assert.Throws<InvalidOperationException>(() => Slides.ReadFrontMatter("layout: slides\nslides.height: 0"));
    }
}
