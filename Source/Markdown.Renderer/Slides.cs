using System.Globalization;
using System.Text.Encodings.Web;
using Markdig;
using Markdig.Extensions.Footnotes;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using YamlDotNet.RepresentationModel;

namespace Markdown.Renderer;

public sealed record Slides(int Width, int Height, bool ShowControls = true, bool ShowLogo = true, bool PublishPdf = true)
{
    internal const string ResourcePolicy = """
        <meta http-equiv="Content-Security-Policy" content="default-src 'self' file:; script-src 'self' file: 'unsafe-inline'; style-src 'self' file: 'unsafe-inline'; img-src 'self' file: data:; frame-src 'none'; object-src 'none'">
        """ + "\n    ";

    private static readonly MarkdownPipeline NotesPipeline = HtmlRenderer.CreatePipeline();

    public static Slides? ReadFrontMatter(string? frontMatter)
    {
        if (FrontMatterYaml.ReadMapping(frontMatter) is not { } metadata ||
            !metadata.Children.TryGetValue(new YamlScalarNode("layout"), out var layout) ||
            layout is not YamlScalarNode { Value: "slides" })
            return null;

        return new Slides(ReadDimension(metadata, "width", 1920), ReadDimension(metadata, "height", 1080),
            ReadSwitch(metadata, "progress"), ReadSwitch(metadata, "logo"), ReadSwitch(metadata, "pdf"));
    }

    private static bool ReadSwitch(YamlMappingNode metadata, string key) =>
        FrontMatterYaml.FindSetting(metadata, "slides", key) switch
        {
            null => true,
            YamlScalarNode { Value: var value } when bool.TryParse(value, out var enabled) => enabled,
            _ => throw new InvalidOperationException($"'slides.{key}' must be true or false.")
        };
    private static int ReadDimension(YamlMappingNode metadata, string key, int fallback) =>
        FrontMatterYaml.FindSetting(metadata, "slides", key) switch
        {
            null => fallback,
            YamlScalarNode { Value: var value } when int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture,
                out var size) && size > 0 => size,
            _ => throw new InvalidOperationException($"'slides.{key}' must be a positive integer.")
        };

    public static string RemoveNotes(string markdown)
    {
        var document = Markdig.Markdown.Parse(markdown, NotesPipeline);
        foreach (var block in document.Reverse().Where(IsSpeakerNote))
            markdown = markdown.Remove(block.Span.Start, block.Span.Length);
        return markdown;
    }

    internal static void RemoveNotes(MarkdownDocument document)
    {
        foreach (var block in document.Where(IsSpeakerNote).ToArray()) document.Remove(block);
        if (document.OfType<FootnoteGroup>().FirstOrDefault() is not { } group) return;
        var referenced = ReferencedFootnotes(document.Where(block => block != group));
        foreach (var note in group.OfType<Footnote>().Where(note => !referenced.Contains(note)).ToArray()) group.Remove(note);
        if (group.Count == 0) document.Remove(group);
    }

    private static bool IsSpeakerNote(Block block) =>
        block is QuoteBlock quote &&
        quote.FirstOrDefault() is ParagraphBlock { Inline.FirstChild: LiteralInline marker } &&
        marker.Content.ToString().Equals("[!SPEAKER]", StringComparison.OrdinalIgnoreCase) &&
        marker.NextSibling is null or LineBreakInline;

    internal string Render(MarkdownDocument document, MarkdownPipeline pipeline, string markdown, string logo,
        bool forPdf = false, string? pdfUrl = null, string? pdfTitle = null)
    {
        var slides = new List<(List<Block> Content, List<QuoteBlock> Notes)>();
        (List<Block> Content, List<QuoteBlock> Notes) current = ([], []);
        var lines = markdown.Split('\n');
        var footnotes = document.OfType<FootnoteGroup>().FirstOrDefault();

        foreach (var block in document)
        {
            if (block is FootnoteGroup) continue;
            if (block is ThematicBreakBlock && lines[block.Line].Trim() == "---" &&
                block.Line > 0 && block.Line + 1 < lines.Length &&
                string.IsNullOrWhiteSpace(lines[block.Line - 1]) &&
                string.IsNullOrWhiteSpace(lines[block.Line + 1]))
            {
                if (current.Content.Count > 0 || current.Notes.Count > 0) slides.Add(current);
                current = ([], []);
            }
            else if (IsSpeakerNote(block))
                current.Notes.Add((QuoteBlock)block);
            else
                current.Content.Add(block);
        }

        if (current.Content.Count > 0 || current.Notes.Count > 0 || slides.Count == 0) slides.Add(current);

        if (forPdf)
        {
            // Keep the original numbered slide slots, even if an entire slide is excluded from print.
            PdfHiddenContent.Remove(document);
            var remaining = document.ToHashSet();
            foreach (var slide in slides)
            {
                slide.Content.RemoveAll(block => !remaining.Contains(block));
                slide.Notes.Clear();
            }
            if (footnotes is not null && !remaining.Contains(footnotes)) footnotes = null;
        }

        var noteFootnotes = new Dictionary<int, FootnoteGroup>();
        if (footnotes is not null)
        {
            var audience = ReferencedFootnotes(slides.SelectMany(slide => slide.Content));
            if (forPdf)
                foreach (var footnote in footnotes.OfType<Footnote>().Where(footnote => !audience.Contains(footnote)).ToArray())
                    footnotes.Remove(footnote);
            for (var index = 0; index < slides.Count; index++)
            {
                var referenced = ReferencedFootnotes(slides[index].Notes);
                foreach (var footnote in footnotes.OfType<Footnote>()
                             .Where(footnote => !audience.Contains(footnote) && referenced.Contains(footnote)).ToArray())
                {
                    if (!noteFootnotes.TryGetValue(index, out var group))
                        noteFootnotes[index] = group = new FootnoteGroup(footnotes.Parser!);
                    footnotes.Remove(footnote);
                    group.Add(footnote);
                }
            }
            if (footnotes.Count > 0) slides[^1].Content.Add(footnotes);
        }

        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var renderer = new Markdig.Renderers.HtmlRenderer(writer);
        pipeline.Setup(renderer);

        writer.WriteLine($"""
            <section class="slide-deck" aria-label="Presentation" tabindex="-1" data-width="{Width}" data-height="{Height}">
            <div class="slide-views">
            <div class="slide-viewport" aria-label="Current slide">
            """);
        for (var index = 0; index < slides.Count; index++)
        {
            var hidden = index == 0 ? "" : " hidden";
            writer.WriteLine($"""<section id="/{index + 1}" class="deck-slide" aria-label="Slide {index + 1} of {slides.Count}"{hidden}><div class="deck-slide-content">""");
            foreach (var block in slides[index].Content) renderer.Render(block);
            writer.WriteLine("</div>");
            if (logo.Length > 0) writer.WriteLine($"""<div class="slide-logo" aria-hidden="true">{logo}</div>""");
            writer.WriteLine("</section>");
        }

        var controlsHidden = ShowControls ? "" : " hidden";
        var pdfDownload = pdfUrl is null ? string.Empty :
            $"<a class=\"slide-download\" href=\"{HtmlEncoder.Default.Encode(pdfUrl)}\" download=\"{HtmlEncoder.Default.Encode(pdfTitle + ".pdf")}\">Download slides as PDF</a>";
        writer.WriteLine($"""
            </div>
            <div class="slide-viewport slide-next" aria-label="Next slide" inert hidden></div>
            </div>
            <div class="slide-controls" role="group" aria-label="Presentation controls"{controlsHidden}>
                <button type="button" data-action="previous" aria-label="Previous slide" disabled>‹</button>
                <span class="slide-count" role="status">1 / {slides.Count}</span>
                <button type="button" data-action="next" aria-label="Next slide">›</button>
                <progress aria-label="Slide progress" value="1" max="{slides.Count}"></progress>
                <button type="button" data-action="blackout" aria-pressed="false">Blank screen</button>
                <button type="button" class="slide-fullscreen-button" data-action="fullscreen" aria-label="Fullscreen" title="Fullscreen (F)">
                    <svg viewBox="0 0 20 20" aria-hidden="true" focusable="false"><path d="M8 3H3v5m9-5h5v5M3 12v5h5m9-5v5h-5"/></svg>
                </button>
                <button type="button" data-action="presenter">Presenter view</button>
                {pdfDownload}
                <button type="button" data-action="controls" aria-label="Hide presentation controls" aria-keyshortcuts="P" title="Hide presentation controls (P)">×</button>
                <span class="slide-timing" hidden><time class="slide-elapsed"></time> · <time class="slide-clock"></time></span>
            </div>
            <p class="slide-message" role="status" hidden></p>
            <aside class="slide-notes" aria-label="Speaker notes" hidden>
            <h2>Speaker notes</h2>
            <div class="slide-note-list">
            """);
        for (var index = 0; index < slides.Count; index++)
        {
            writer.WriteLine("""<div class="slide-note" hidden>""");
            foreach (var note in slides[index].Notes)
            {
                var paragraph = (ParagraphBlock)note[0];
                var content = paragraph.Inline!.FirstChild!.NextSibling;
                if (content is LineBreakInline) content = content.NextSibling;
                if (content is not null)
                {
                    renderer.Write("<p>");
                    for (var inline = content; inline is not null; inline = inline.NextSibling)
                        renderer.Render(inline);
                    renderer.WriteLine("</p>");
                }
                foreach (var block in note.Skip(1)) renderer.Render(block);
            }
            if (noteFootnotes.TryGetValue(index, out var footnoteGroup)) renderer.Render(footnoteGroup);
            writer.WriteLine("</div>");
        }
        writer.WriteLine("""</div><ol class="slide-note-references" hidden></ol></aside></section>""");
        return writer.ToString();
    }

    private static HashSet<Footnote> ReferencedFootnotes(IEnumerable<Block> blocks)
    {
        var result = new HashSet<Footnote>();
        foreach (var block in blocks) Collect(block);
        return result;

        void Collect(Block block)
        {
            foreach (var link in block.Descendants<FootnoteLink>())
                if (!link.IsBackLink && result.Add(link.Footnote)) Collect(link.Footnote);
        }
    }
}
