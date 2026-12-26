namespace Markdown.Renderer.Test;

public class TableTest
{
    [Fact]
    public void WrapsPipeTablesInScrollableContainers()
    {
        const string markdown = "| Name | Value |\n| --- | --- |\n| Flowchart | `flowchart LR` |\n";

        var html = new HtmlRenderer().RenderMarkdownFragment(markdown).ReplaceLineEndings("\n");

        Assert.Contains("<div class=\"table-wrapper\">\n<table>", html);
        Assert.Contains("</table>\n</div>", html);
    }

    [Fact]
    public void WrapsGridTablesInScrollableContainers()
    {
        const string markdown = "+------+-------+\n| Name | Value |\n+======+=======+\n| One  | Two   |\n+------+-------+\n";

        var html = new HtmlRenderer().RenderMarkdownFragment(markdown).ReplaceLineEndings("\n");

        Assert.Contains("<div class=\"table-wrapper\">\n<table>", html);
        Assert.Contains("</table>\n</div>", html);
    }

    [Fact]
    public void PreservesBaseStylesForRawHtmlTables()
    {
        const string markdown = "<table>\n<tr><td>Raw table</td></tr>\n</table>\n";
        var outputPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var renderer = new HtmlRenderer();

        try
        {
            var html = renderer.RenderMarkdownFragment(markdown);
            renderer.PrepareBasePath(outputPath);
            var css = File.ReadAllText(Path.Combine(outputPath, "css", "main.css")).ReplaceLineEndings("\n");

            Assert.Contains("<table>", html);
            Assert.DoesNotContain("table-wrapper", html);
            Assert.Contains("table {\n    width: 100%;\n    border-collapse: collapse;\n    margin: 1.5rem 0;\n}", css);
            Assert.Contains(".table-wrapper > table {\n    margin: 0;\n}", css);
        }
        finally
        {
            if (Directory.Exists(outputPath)) Directory.Delete(outputPath, recursive: true);
        }
    }

    [BrowserFact]
    public async Task DistinguishesLocalizedNumbersFromVersionStrings()
    {
        static async Task Check(string locale, string larger, string smaller)
        {
            var table = new HtmlRenderer().RenderMarkdownFragment(
                $"| ID | Value |\n| --- | --- |\n| B | {larger} |\n| A | {smaller} |");
            var output = await TestBrowser.DumpDom($$"""
                <!doctype html><meta charset="utf-8"><body data-table-sort="{{locale}}">{{table}}
                <script>{{Resources.ScriptContent("tables")}}</script>
                <script>
                    document.querySelectorAll("th button")[1].click();
                    document.body.dataset.first = document.querySelector("td").textContent;
                </script>
                """);
            Assert.Contains("data-first=\"A\"", output);
        }

        await Check("de-DE", "2.0.0", "1.100.0");
        await Check("de-DE", "1.234,50", "999,90");
        await Check("fr-FR", "1 234,50", "999,90");
        await Check("ar-EG", "٧٫٩", "٧٫١٠");
    }

    [BrowserFact]
    public async Task SortsEachTableIndependentlyAndPreservesRowContent()
    {
        const string markdown = """
            | ID | GB | Date |
            | --- | --- | --- |
            | [A10](drive) | 128,00 | 2025-02-01 |
            | A2 | **7,10** | 2024-12-31 |
            | A3 | 7,9 | 2025-01-01 |
            | A4 | – | |
            | A5 | | |
            """;
        var table = new HtmlRenderer().RenderMarkdownFragment(markdown);
        var output = await TestBrowser.DumpDom($$"""
            <!doctype html><body data-table-sort="de-DE">{{table}}{{table}}
            <script>{{Resources.ScriptContent("tables")}}</script>
            <script>
                const [first, second] = document.querySelectorAll("table");
                const link = first.querySelector("a");
                const ids = table => Array.from(table.tBodies[0].rows, row => row.cells[0].textContent).join(",");
                const buttons = first.querySelectorAll("button");
                const result = document.body.dataset;
                result.initial = ids(first);
                buttons[1].click();
                result.asc = ids(first);
                buttons[1].click();
                result.desc = ids(first);
                result.direction = first.querySelector("[aria-sort]").getAttribute("aria-sort");
                result.other = ids(second);
                buttons[0].click();
                result.natural = ids(first);
                const [column, direction] = document.querySelectorAll("select");
                column.value = "2";
                column.dispatchEvent(new Event("change"));
                result.dates = ids(first);
                direction.value = "descending";
                direction.dispatchEvent(new Event("change"));
                result.reverse = ids(first);
                column.value = "-1";
                column.dispatchEvent(new Event("change"));
                result.reset = ids(first);
                result.preserved = first.querySelector("a") === link && first.querySelector("strong").textContent === "7,10";
            </script>
            """);
        Assert.Contains("data-initial=\"A10,A2,A3,A4,A5\"", output);
        Assert.Contains("data-asc=\"A2,A3,A10,A4,A5\"", output);
        Assert.Contains("data-desc=\"A10,A3,A2,A4,A5\"", output);
        Assert.Contains("data-direction=\"descending\"", output);
        Assert.Contains("data-other=\"A10,A2,A3,A4,A5\"", output);
        Assert.Contains("data-natural=\"A2,A3,A4,A5,A10\"", output);
        Assert.Contains("data-dates=\"A2,A3,A10,A4,A5\"", output);
        Assert.Contains("data-reverse=\"A10,A3,A2,A4,A5\"", output);
        Assert.Contains("data-reset=\"A10,A2,A3,A4,A5\"", output);
        Assert.Contains("data-preserved=\"true\"", output);
    }
}
