using System.Net;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Footnotes;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Markdown.Document.Model;
using Markdown.Document.Model.Impl;

namespace Markdown.Document.Impl;

public class MarkdownDocumentReader : IMarkdownDocumentReader
{
    private static readonly MarkdownPipeline LinkParsingPipeline =
        new MarkdownPipelineBuilder().UseFootnotes().UsePreciseSourceLocation().Build();
    private static readonly MarkdownPipeline HeadingAttributesPipeline =
        new MarkdownPipelineBuilder().UseGenericAttributes().UsePreciseSourceLocation().Build();
    private static readonly Regex MermaidLinkedDiagramHeaderRegex = new(
        @"^(?:(?:flowchart|graph)(?:[ \t]+(?:TB|TD|BT|LR|RL))?[ \t]*(?:;.*)?|stateDiagram(?:-v2)?[ \t]*;?|xychart(?:-beta)?(?:[ \t]+vertical)?)[ \t]*(?:%%.*)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex MermaidNodeLinkRegex = new(
        "^click[ \\t]+(?<id>[\\p{L}\\p{N}_-]+)[ \\t]+(?:href[ \\t]+)?(?:\"(?<doubleUrl>[^\"]*)\"|'(?<singleUrl>[^']*)'|(?<bareUrl>[^ \\t]+?))(?:[ \\t]+\"[^\"]*\")?[ \\t]*;?[ \\t]*(?:%%.*)?$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PlantUmlNodeLinkRegex = new(
        "^url[ \\t]+of[ \\t]+(?<id>[\\p{L}\\p{N}_.]+)[ \\t]+is[ \\t]+\\[\\[(?<url>[^\\]]+)\\]\\][ \\t]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex HtmlUrlAttributeRegex = new(
        "(?<![\\w-])(?:src|href|poster)\\s*=\\s*(?:\"(?<double>[^\"]*)\"|'(?<single>[^']*)')",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlCommentRegex = new("<!--.*?(?:-->|$)", RegexOptions.Compiled | RegexOptions.Singleline);

    public IMarkdownHeader ReadHeader(string input)
    {
        var content = input.Replace("\r", "");
        var m = Regex.Match(content, RegExPattern.MarkdownHeader);

        var frontMatter = string.Empty;
        var title = string.Empty;

        if (!m.Success) return new MarkdownHeader(title, frontMatter);
        title = RemoveHeadingAttributes(m.Groups["titleName"].Value);
        frontMatter = m.Groups["frontMatter"].Value;

        return new MarkdownHeader(title, frontMatter);
    }

    /// <summary>
    /// Removes a trailing attribute block such as <c>{#id}</c> or <c>{.pdf-hidden}</c>, which the rendered heading does
    /// not show either. Markdig decides what counts as attributes, and the rest of the title keeps its Markdown.
    /// </summary>
    private static string RemoveHeadingAttributes(string title)
    {
        if (!title.Contains('{')) return title;
        var markdown = "# " + title;
        if (Markdig.Markdown.Parse(markdown, HeadingAttributesPipeline).FirstOrDefault() is not HeadingBlock heading ||
            heading.TryGetAttributes() is null)
            return title;

        var end = heading.Inline?.Descendants<Inline>().Select(inline => inline.Span.End).DefaultIfEmpty(-1).Max() ?? -1;
        return end < 2 ? string.Empty : markdown[2..(end + 1)].TrimEnd();
    }

    public IEnumerable<IMarkdownLink> ReadLinks(string input) => ReadAnalysis(input).Links;

    public MarkdownDocumentAnalysis ReadAnalysis(string input)
    {
        var content = input.Replace("\r", "");
        var document = Markdig.Parsers.MarkdownParser.Parse(content, LinkParsingPipeline);
        var definitions = Markdig.Syntax.LinkReferenceDefinitionExtensions
            .GetLinkReferenceDefinitions(document, addGroup: false);
        var footnoteDefinitions = definitions?.OfType<FootnoteLinkReferenceDefinition>().ToArray() ?? [];
        var markdownLinks = document.Descendants<LinkInline>()
            .Concat(footnoteDefinitions.SelectMany(definition => definition.Footnote.Descendants<LinkInline>()))
            .Distinct()
            .Select(link =>
            {
                var url = link.Url ?? "";
                var literals = link.Descendants<LiteralInline>().ToArray();
                var text = literals.Length == 1 ? literals[0].ToString() : "";
                var isImage = link.IsImage;
                var lineNumber = link.Line + 1;
                return new MarkdownLink(text, url, isImage, lineNumber);
            });
        var diagramLinks = document.Descendants<FencedCodeBlock>().SelectMany(ReadDiagramLinks);
        var htmlLinks = ReadHtmlLinks(document);
        var footnotes = ReadFootnotes(document, definitions);

        return new MarkdownDocumentAnalysis(
            markdownLinks.Concat(diagramLinks).Concat(htmlLinks).ToArray(),
            footnotes.UnusedFootnotes,
            footnotes.DuplicateFootnotes,
            document.Descendants<FencedCodeBlock>()
                .Where(block => block.Info?.Trim().ToLowerInvariant() is "plantuml" or "puml")
                .Select(block => new MarkdownPlantUmlBlock(block.Lines.ToString(), block.Line + 1))
                .ToArray());
    }

    private static (IReadOnlyList<MarkdownFootnote> UnusedFootnotes, IReadOnlyList<MarkdownFootnote> DuplicateFootnotes)
        ReadFootnotes(
            Markdig.Syntax.MarkdownDocument document,
            LinkReferenceDefinitionGroup? definitions)
    {
        if (definitions is null) return ([], []);

        var definitionNodes = definitions.OfType<FootnoteLinkReferenceDefinition>().ToArray();
        var duplicateFootnotes = definitionNodes
            .GroupBy(definition => definition.Footnote.Label!, StringComparer.OrdinalIgnoreCase)
            .SelectMany(group => group.Skip(1).Select(definition =>
                new MarkdownFootnote(definition.Footnote.Label!, definition.Line + 1)))
            .ToArray();

        var footnotes = definitions.Links.Values
            .OfType<FootnoteLinkReferenceDefinition>()
            .Select(definition => definition.Footnote)
            .ToArray();
        var reachableFootnotes = FindReachableFootnotes(document,
            definitionNodes.Select(definition => definition.Footnote).ToArray());
        var unusedFootnotes = footnotes
            .Where(footnote => !reachableFootnotes.Contains(footnote))
            .Select(footnote => new MarkdownFootnote(footnote.Label!, footnote.Line + 1))
            .ToArray();

        return (unusedFootnotes, duplicateFootnotes);
    }

    private static HashSet<Footnote> FindReachableFootnotes(
        Markdig.Syntax.MarkdownDocument document,
        IReadOnlyCollection<Footnote> footnotes)
    {
        var reachable = new HashSet<Footnote>();
        var referencesInsideFootnotes = footnotes
            .SelectMany(footnote => footnote.Descendants<FootnoteLink>())
            .ToHashSet();
        var pending = new Stack<Footnote>(document.Descendants<FootnoteLink>()
            .Where(reference => !reference.IsBackLink && !referencesInsideFootnotes.Contains(reference))
            .Select(reference => reference.Footnote));

        while (pending.TryPop(out var footnote))
        {
            if (!reachable.Add(footnote)) continue;
            foreach (var reference in footnote.Descendants<FootnoteLink>())
            {
                if (!reference.IsBackLink) pending.Push(reference.Footnote);
            }
        }

        return reachable;
    }

    /// <summary>
    /// Reads <c>src</c>, <c>href</c> and <c>poster</c> attributes from raw HTML, such as
    /// <c>&lt;iframe src="assets/demo/index.html"&gt;</c>, so their files are checked and copied like Markdown links.
    /// </summary>
    private static IEnumerable<IMarkdownLink> ReadHtmlLinks(Markdig.Syntax.MarkdownDocument document)
    {
        foreach (var block in document.Descendants<HtmlBlock>())
        {
            if (block.Lines.Lines == null) continue;
            // The whole block is read at once so tags and comments may span lines.
            var html = string.Join('\n', block.Lines.Lines.Take(block.Lines.Count).Select(line => line.Slice.ToString()));
            foreach (var (destination, index) in ReadHtmlAttributeUrlsWithIndex(html))
                yield return new MarkdownLink(string.Empty, destination, false, block.Line + html[..index].Count(c => c == '\n') + 1);
        }

        foreach (var inline in document.Descendants<HtmlInline>())
        {
            foreach (var (destination, _) in ReadHtmlAttributeUrlsWithIndex(inline.Tag))
                yield return new MarkdownLink(string.Empty, destination, false, inline.Line + 1);
        }
    }

    /// <summary>Reads the local and remote URLs in <c>src</c>, <c>href</c> and <c>poster</c> attributes, outside comments.</summary>
    internal static IEnumerable<string> ReadHtmlAttributeUrls(string html) =>
        ReadHtmlAttributeUrlsWithIndex(html).Select(url => url.Destination);

    private static IEnumerable<(string Destination, int Index)> ReadHtmlAttributeUrlsWithIndex(string html)
    {
        // Comments are blanked out instead of removed so match positions still give the right line.
        var withoutComments = HtmlCommentRegex.Replace(html, comment =>
            new string(comment.Value.Select(c => c == '\n' ? '\n' : ' ').ToArray()));
        return HtmlUrlAttributeRegex.Matches(withoutComments)
            .Select(match => (Destination: WebUtility.HtmlDecode(match.Groups["double"].Success
                ? match.Groups["double"].Value
                : match.Groups["single"].Value), match.Index))
            .Where(url => !string.IsNullOrWhiteSpace(url.Destination));
    }

    private static IEnumerable<IMarkdownLink> ReadDiagramLinks(FencedCodeBlock block)
    {
        var language = block.Info?.Trim().Split([' ', '\t'], 2)[0]?.ToLowerInvariant();
        if (language == "mermaid" && !HasMermaidNodeLinks(block)) yield break;

        var linkRegex = language switch
        {
            "mermaid" or "context" => MermaidNodeLinkRegex,
            "plantuml" or "puml" => PlantUmlNodeLinkRegex,
            _ => null
        };

        if (linkRegex == null || block.Lines.Lines == null) yield break;

        for (var index = 0; index < block.Lines.Lines.Length; index++)
        {
            var line = block.Lines.Lines[index].Slice.ToString().Trim();
            var match = linkRegex.Match(line);
            if (!match.Success) continue;

            var destination = match.Groups["url"].Success ? match.Groups["url"].Value
                : match.Groups["doubleUrl"].Success ? match.Groups["doubleUrl"].Value
                : match.Groups["singleUrl"].Success ? match.Groups["singleUrl"].Value
                : match.Groups["bareUrl"].Value;
            yield return new MarkdownLink(match.Groups["id"].Value, destination, false, block.Line + index + 2);
        }
    }

    private static bool HasMermaidNodeLinks(FencedCodeBlock block)
    {
        if (block.Lines.Lines == null) return false;

        var first = true;
        var frontMatter = false;
        foreach (var line in block.Lines.Lines.Take(block.Lines.Count))
        {
            var text = line.Slice.ToString().Trim();
            if (text.Length == 0 || text.StartsWith("%%", StringComparison.Ordinal)) continue;
            if (first && text == "---")
            {
                frontMatter = true;
                first = false;
                continue;
            }
            if (frontMatter)
            {
                if (text == "---") frontMatter = false;
                continue;
            }
            return MermaidLinkedDiagramHeaderRegex.IsMatch(text);
        }

        return false;
    }

}
