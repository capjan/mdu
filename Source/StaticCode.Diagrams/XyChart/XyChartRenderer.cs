using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using StaticCode.Diagrams.Text;
using static StaticCode.Diagrams.Svg.SvgText;

namespace StaticCode.Diagrams.XyChart;

internal static class XyChartRenderer
{
    private static readonly Regex Header = new(@"^xychart(?:-beta)?(?:\s|$)", RegexOptions.CultureInvariant);
    private static readonly Regex LabelList = new("""\G\s*(?:"(?<label>[^"]*)"|(?<label>[^",\s]+))\s*(?:,|$)""",
        RegexOptions.CultureInvariant);
    private static readonly Regex Click = new(
        """^s(?<series>[1-9][0-9]*)p(?<point>[1-9][0-9]*)[ \t]+href[ \t]+(?:"(?<url>[^"]+)"|'(?<url>[^']+)'|(?<url>[^\s"';]+))[ \t]*;?[ \t]*(?:%%.*)?$""",
        RegexOptions.CultureInvariant);

    public static bool CanRender(string source) => Header.IsMatch(
        source.Split('\n').Select(line => line.Trim()).FirstOrDefault(line => line.Length > 0 && !line.StartsWith("%%")) ?? "");

    public static string Render(string source)
    {
        string? title = null, xTitle = null, yTitle = null;
        string[]? categories = null;
        (double Min, double Max)? xRange = null, yRange = null;
        var series = new List<Series>();
        var clicks = new List<(int Series, int Point, string Url, int Line)>();
        var lines = source.Split('\n');

        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index].Trim();
            if (line.Length == 0 || line.StartsWith("%%", StringComparison.Ordinal)) continue;
            var separator = line.IndexOfAny([' ', '\t']);
            var command = separator < 0 ? line : line[..separator];
            var arguments = separator < 0 ? "" : line[(separator + 1)..].Trim();
            var number = index + 1;
            switch (command)
            {
                case "xychart" or "xychart-beta" when arguments is "" or "vertical":
                    break;
                case "title":
                    title = Unquote(arguments);
                    break;
                case "x-axis" or "y-axis":
                    var isX = command == "x-axis";
                    var label = ReadAxis(arguments, number, isX, out var labels, out var range);
                    if (isX) (xTitle, categories, xRange) = (label, labels, range);
                    else (yTitle, yRange) = (label, range);
                    break;
                case "bar" or "line" when arguments.StartsWith('[') && arguments.EndsWith(']'):
                    var values = arguments[1..^1].Split(',').Select(value => ReadNumber(value, number)).ToArray();
                    if (series.Count == 16 || values.Length > 500)
                        throw new DiagramSyntaxException("XY charts support up to 16 series of 500 values.", number);
                    series.Add(new Series(command == "bar", values, number));
                    break;
                case "click":
                    var click = Click.Match(arguments);
                    if (!click.Success ||
                        !int.TryParse(click.Groups["series"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var seriesNumber) ||
                        !int.TryParse(click.Groups["point"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var pointNumber))
                        throw new DiagramSyntaxException("Expected a click target such as s1p2 followed by href and a destination.", number);
                    clicks.Add((seriesNumber - 1, pointNumber - 1, click.Groups["url"].Value, number));
                    break;
                default:
                    throw new DiagramSyntaxException($"Unsupported XY chart statement '{command}'.", number);
            }
        }

        if (series.Count == 0) throw new DiagramSyntaxException("An XY chart needs a line or bar series.", 1);
        if (yRange is { } bounds)
            foreach (var item in series)
                if (item.Values.Any(value => value < bounds.Min || value > bounds.Max))
                    throw new DiagramSyntaxException("The y-axis range must contain every plotted value.", item.Line);
        var count = series.Max(item => item.Values.Length);
        if (categories is not null && count > categories.Length)
            throw new DiagramSyntaxException("There are more values than x-axis categories.", 1);
        var links = new Dictionary<(int Series, int Point), string>();
        foreach (var click in clicks)
        {
            if (click.Series >= series.Count || click.Point >= series[click.Series].Values.Length)
                throw new DiagramSyntaxException("The click target does not identify a plotted value.", click.Line);
            if (SafeHref(click.Url) is { } href) links[(click.Series, click.Point)] = href;
        }
        return Write(title, xTitle, yTitle, categories, xRange, yRange, series, categories?.Length ?? count, links);
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && value.StartsWith('"') && value.EndsWith('"') ? value[1..^1] : value;

    private static readonly Regex AxisParts = new(
        """^(?:"(?<title>[^"]*)"\s*|(?<title>[^\s\[\]"]+)\s+(?=\[|[+-]?(?:\d|\.\d)))?(?<extent>.*)$""",
        RegexOptions.CultureInvariant);

    private static string ReadAxis(string arguments, int line, bool allowCategories, out string[]? labels,
        out (double Min, double Max)? range)
    {
        labels = null;
        range = null;
        var parts = AxisParts.Match(arguments);
        var extent = parts.Groups["extent"].Value;
        var title = parts.Groups["title"].Value;
        if (allowCategories && extent.StartsWith('[') && extent.EndsWith(']'))
        {
            var list = extent[1..^1];
            var matches = LabelList.Matches(list);
            if (matches.Count == 0 || matches[^1].Index + matches[^1].Length != list.Length ||
                matches.Count > 500 || list.TrimEnd().EndsWith(','))
                throw new DiagramSyntaxException("Expected a list of x-axis categories.", line);
            labels = matches.Select(match => match.Groups["label"].Value).ToArray();
            return title;
        }

        var bounds = extent.Split("-->", StringSplitOptions.TrimEntries);
        if (bounds.Length == 1)
        {
            if (extent.Length == 0) return title;
            if (title.Length == 0 && !extent.Any(character => char.IsWhiteSpace(character) || character is '"' or '[' or ']'))
                return extent;
            throw new DiagramSyntaxException("Expected an axis title, numeric range, or x-axis categories.", line);
        }
        if (bounds.Length != 2) throw new DiagramSyntaxException("Expected an axis range from minimum to maximum.", line);
        var min = ReadNumber(bounds[0], line);
        var max = ReadNumber(bounds[1], line);
        if (min >= max) throw new DiagramSyntaxException("An axis maximum must be greater than its minimum.", line);
        range = (min, max);
        return title;
    }

    private static double ReadNumber(string value, int line) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) &&
        double.IsFinite(number) && Math.Abs(number) <= 1e100
            ? number : throw new DiagramSyntaxException("Expected a finite chart number.", line);

    private static string Write(string? title, string? xTitle, string? yTitle, string[]? categories,
        (double Min, double Max)? xRange, (double Min, double Max)? yRange,
        List<Series> series, int count, Dictionary<(int Series, int Point), string> links)
    {
        const double left = 68, width = 654;
        var top = string.IsNullOrEmpty(title) ? 42 : 76;
        var height = 304 - top;
        var data = series.SelectMany(item => item.Values).ToArray();
        var min = data.Min();
        var max = data.Max();
        var barCount = series.Count(item => item.Bar);
        if (barCount > 0) (min, max) = (Math.Min(0, min), Math.Max(0, max));
        if (min == max)
        {
            var padding = Math.Max(1, Math.Abs(min) * .1);
            (min, max) = (min - padding, max + padding);
        }
        (min, max) = yRange ?? (min, max);

        double X(int index) => left + (index + .5) * width / count;
        double Y(double value) => top + (1 - (Math.Clamp(value, min, max) - min) / (max - min)) * height;
        var role = links.Count > 0 ? "group" : "img";
        var canvasHeight = string.IsNullOrEmpty(xTitle) ? 350 : 376;
        var svg = new StringBuilder($"<svg xmlns=\"http://www.w3.org/2000/svg\" class=\"diagram diagram-xychart\" viewBox=\"0 0 760 {canvasHeight}\" width=\"760\" height=\"{canvasHeight}\" role=\"{role}\" aria-label=\"{Escape(title ?? "XY chart")}\">");
        if (!string.IsNullOrEmpty(title)) Text(title, left, 32, "start", "diagram-xy-title");
        if (!string.IsNullOrEmpty(yTitle)) Text(yTitle, left, top - 14, "start");
        if (!string.IsNullOrEmpty(xTitle)) Text(xTitle, left + width / 2, 357);

        for (var index = 0; index <= 5; index++)
        {
            var value = min + (max - min) * index / 5;
            var y = Y(value);
            var gridClass = index == 0 ? "diagram-xy-grid diagram-xy-baseline" : "diagram-xy-grid";
            svg.Append($"<line class=\"{gridClass}\" x1=\"{F(left)}\" x2=\"{F(left + width)}\" y1=\"{F(y)}\" y2=\"{F(y)}\"/>");
            Text(NumberLabel(value), left - 12, y + 4, "end");
        }

        var lastLabelEdge = 0.0;
        for (var index = 0; index < count; index++)
        {
            var label = FitCategory(Category(index), 2 * Math.Min(X(index) - 8, 752 - X(index)));
            var halfWidth = TextMetrics.Width(label) / 2;
            if (X(index) - halfWidth < lastLabelEdge) continue;
            Text(label, X(index), top + height + 24);
            lastLabelEdge = X(index) + halfWidth + 18;
        }

        var barWidth = width / count * .72 / Math.Max(1, barCount);
        var barIndex = 0;
        // Draw bars below lines regardless of declaration order, while keeping source indices for links and colors.
        foreach (var (item, index) in series.Select((item, index) => (item, index)).OrderByDescending(plot => plot.item.Bar))
        {
            var color = $"diagram-xy-series-{index % 4}";
            if (item.Bar)
            {
                var baseline = Y(0);
                for (var i = 0; i < item.Values.Length; i++)
                {
                    var x = X(i) + (barIndex - barCount / 2.0) * barWidth;
                    var y = Y(item.Values[i]);
                    var barTop = Math.Min(y, baseline);
                    var barHeight = Math.Abs(y - baseline);
                    Mark(index, i, item.Values[i], x, barTop, barWidth, barHeight,
                        $"<rect class=\"diagram-xy-bar {color}\" x=\"{F(x)}\" y=\"{F(barTop)}\" width=\"{F(barWidth)}\" height=\"{F(barHeight)}\" rx=\"{F(Math.Min(5, barWidth / 2))}\"");
                }
                barIndex++;
            }
            else
            {
                var path = string.Join(' ', item.Values.Select((value, i) => $"{(i == 0 ? "M" : "L")}{F(X(i))},{F(Y(value))}"));
                svg.Append($"<path class=\"diagram-xy-line {color}\" d=\"{path}\"/>");
                for (var i = 0; i < item.Values.Length; i++)
                {
                    var x = X(i);
                    var y = Y(item.Values[i]);
                    Mark(index, i, item.Values[i], x - 6, y - 6, 12, 12,
                        $"<circle class=\"diagram-xy-point {color}\" cx=\"{F(x)}\" cy=\"{F(y)}\" r=\"4\"");
                }
                if (series.Count == 1 && item.Values.Length > 1)
                {
                    Endpoint(0, item.Values[0]);
                    Endpoint(item.Values.Length - 1, item.Values[^1]);
                }
            }
        }

        return svg.Append("</svg>").ToString();

        string Category(int index) => categories?[index] ?? (xRange is { } range
            ? NumberLabel(range.Min + (range.Max - range.Min) * index / Math.Max(1, count - 1))
            : NumberLabel(index + 1));

        string ValueLabel(int index, double value) =>
            Escape($"{Category(index)} · {value.ToString("G", CultureInfo.InvariantCulture)}");

        void Endpoint(int index, double value)
        {
            var y = Y(value);
            Text(NumberLabel(value), X(index), y + (y - top < 23 ? 21 : -12), "middle", "diagram-xy-value");
        }

        void Mark(int seriesIndex, int point, double value, double x, double y, double w, double h, string element)
        {
            var label = ValueLabel(point, value);
            if (!links.TryGetValue((seriesIndex, point), out var href))
            {
                svg.Append($"{element} data-tooltip=\"{label}\"/>");
                return;
            }

            var hitHeight = Math.Max(12, h);
            var bounds = $"{F(x)} {F(y - (hitHeight - h) / 2)} {F(w)} {F(hitHeight)}";
            svg.Append($"<a class=\"diagram-link diagram-xy-link\" href=\"{href}\" aria-label=\"{label}\" data-tooltip=\"{label}\" data-pdf-bounds=\"{bounds}\">");
            svg.Append($"<rect class=\"diagram-xy-hit\" fill=\"none\" pointer-events=\"all\" x=\"{F(x)}\" y=\"{F(y - (hitHeight - h) / 2)}\" width=\"{F(w)}\" height=\"{F(hitHeight)}\"/>");
            svg.Append($"{element}/></a>");
        }

        void Text(string text, double x, double y, string anchor = "middle", string css = "diagram-xy-label") =>
            svg.Append($"<text class=\"{css}\" font-size=\"{(css == "diagram-xy-title" ? 20 : 14)}\" x=\"{F(x)}\" y=\"{F(y)}\" text-anchor=\"{anchor}\">{Escape(text)}</text>");
    }

    private static string FitCategory(string label, double width)
    {
        if (TextMetrics.Width(label) <= width) return label;
        var shortened = new StringBuilder();
        var remaining = width - TextMetrics.Width("…");
        foreach (var rune in label.EnumerateRunes())
        {
            var text = rune.ToString();
            remaining -= TextMetrics.Width(text);
            if (remaining < 0) break;
            shortened.Append(text);
        }
        return shortened.Append('…').ToString();
    }

    private static string NumberLabel(double number) => number.ToString("G5", CultureInfo.InvariantCulture);

    private sealed record Series(bool Bar, double[] Values, int Line);
}
