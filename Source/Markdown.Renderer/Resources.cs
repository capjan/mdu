using Core.Resources;

namespace Markdown.Renderer;

public static class Resources
{
    private static readonly ResourceService R = ResourceService.FromType(typeof(Resources));
    public static string CssContent() => R.GetStringByName("Markdown.Renderer.Res.Css.main.css");
    public static string HtmlTemplateContent() => R.GetStringByName("Markdown.Renderer.Res.Html.main.html");
    internal static string SlidesCssContent() => R.GetStringByName("Markdown.Renderer.Res.Css.slides.css");
    internal static string ScriptContent(string name) => R.GetStringByName($"Markdown.Renderer.Res.Js.{name}.js");
    public static string IconSearchScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.icon-search.js");
    public static string HeroCssContent() => R.GetStringByName("Markdown.Renderer.Res.Css.hero.css");
    public static string HeroScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.hero.js");
    public static string HeroBeachScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.hero-beach.js");
    public static string HeroEffectsScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.hero-effects.js");
    public static string HeroPlaygroundScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.hero-playground.js");
    public static string DashboardCssContent() => R.GetStringByName("Markdown.Renderer.Res.Css.dashboard.css");
    public static string DashboardScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.dashboard.js");
    public static string DashboardFoldsScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.dashboard-folds.js");
    public static string IsometricDiagramScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.isometric-diagram.js");
    public static string ImageLightboxScriptContent() => R.GetStringByName("Markdown.Renderer.Res.Js.image-lightbox.js");
}
