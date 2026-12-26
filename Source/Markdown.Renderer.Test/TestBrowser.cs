using System.Diagnostics;

namespace Markdown.Renderer.Test;

internal static class TestBrowser
{
    internal static async Task<string> DumpDom(string html)
    {
        var browser = FindBrowser() ?? throw new InvalidOperationException("The browser test was not skipped when Chrome or Chromium was unavailable.");
        var directory = Path.Combine(Path.GetTempPath(), "mdu-browser-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var page = Path.Combine(directory, "index.html");
            await File.WriteAllTextAsync(page, html);

            var start = new ProcessStartInfo(browser) { RedirectStandardOutput = true };
            foreach (var argument in new[]
                     {
                         "--headless=new", "--no-sandbox", "--disable-gpu", "--no-first-run",
                         "--user-data-dir=" + Path.Combine(directory, "profile"), "--virtual-time-budget=5000",
                         "--dump-dom", new Uri(page).AbsoluteUri
                     })
                start.ArgumentList.Add(argument);
            using var process = Process.Start(start)!;
            var outputTask = process.StandardOutput.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch
            {
                if (!process.HasExited) process.Kill(entireProcessTree: true);
                throw;
            }
            var output = await outputTask;

            Assert.Equal(0, process.ExitCode);
            return output;
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    internal static string? FindBrowser()
    {
        var configured = Environment.GetEnvironmentVariable("MDU_TEST_BROWSER");
        if (!string.IsNullOrWhiteSpace(configured)) return CanLaunch(configured) ? configured : null;

        configured = Environment.GetEnvironmentVariable("MDU_BENCHMARK_BROWSER");
        if (!string.IsNullOrWhiteSpace(configured) && CanLaunch(configured)) return configured;

        string[] candidates = OperatingSystem.IsMacOS()
            ? ["/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"]
            : OperatingSystem.IsWindows()
                ? [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Google/Chrome/Application/chrome.exe")]
                : ["google-chrome", "chromium", "chromium-browser"];
        return candidates.FirstOrDefault(CanLaunch);
    }

    private static bool CanLaunch(string executable) =>
        File.Exists(executable) || Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator)
            .Any(directory => File.Exists(Path.Combine(directory, executable))) == true;
}

public sealed class BrowserFactAttribute : FactAttribute
{
    public BrowserFactAttribute()
    {
        if (TestBrowser.FindBrowser() is null)
            Skip = "Chrome or Chromium is required for this browser test.";
    }
}
