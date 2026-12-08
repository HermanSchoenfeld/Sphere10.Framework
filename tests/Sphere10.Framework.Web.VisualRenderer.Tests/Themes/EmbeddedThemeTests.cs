// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AngleSharp.Html.Parser;
using Sphere10.Framework.Web.VisualRenderer;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class EmbeddedThemeTests {
	// The test cases of the demo's assets are named before the Framework starts, so the demo reads the built-in themes itself.
	private static readonly Lazy<HtmlRenderResult> _renderedDemo =
		new(() => new HtmlRenderer(new ThemeCatalog(new BuiltInThemeProvider())).Render(CreateDemo(), new RenderOptions { AssetBaseUrl = "/render-assets" }));

	[Test]
	public void RendererAssemblyHasNoNotionOrHtmlParserDependencies() {
		Assert.That(typeof(ThemeCatalog).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name), Has.None.EqualTo("LocalNotion.Core"));
		Assert.That(typeof(ThemeCatalog).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name), Has.None.EqualTo("Notion.Client"));
		Assert.That(typeof(ThemeCatalog).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name), Has.None.EqualTo("AngleSharp"));
	}

	[Test]
	public void ArchiveIncludesAllNamedThemesAndHiddenConfigs() {
		Assert.That(BundledThemes().Count(), Is.GreaterThan(200));
	}

	[Test]
	public void BuiltInResourcesAreOneArchiveWithNoSourceFiles() {
		Assert.That(typeof(BuiltInThemeProvider).Assembly.GetManifestResourceNames(),
			Is.EqualTo(new[] { "Sphere10.Framework.Web.VisualRenderer.Themes.zip" }));
		var themes = new BuiltInThemeProvider();
		var paths = themes.GetThemeNames().SelectMany(theme => themes.ReadTheme(theme).Keys.Select(path => theme + "/" + path)).ToArray();
		Assert.That(paths, Does.Contain("default/.config.json"));
		Assert.That(paths, Does.Contain(".mermaid/resources/mermaid/mermaid-11.12.0.min.js"));
		Assert.That(paths.Any(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)), Is.False);
		Assert.That(paths.All(path => !path.Contains('\\') && !path.StartsWith('/')), Is.True);
	}

	[Test]
	public void EachReadOfAThemeIsItsOwnCopy() {
		var themes = new BuiltInThemeProvider();
		var first = themes.ReadTheme("default")["paragraph.html"];
		var second = themes.ReadTheme("default")["paragraph.html"];
		Assert.That(first, Is.EqualTo(second).And.Not.Empty);
		Assert.That(first, Is.Not.SameAs(second));
	}

	[TestCaseSource(nameof(BundledThemes))]
	public void BuiltInThemeHasDependencyBundleAndResolvesTemplateAssetTokens(string theme) {
		var session = new ThemeCatalog().CreateSession(["default", theme], RenderEnvironment.Offline, RenderMode.ReadOnly);
		Assert.That(session.Assets.Count, Is.GreaterThan(10), "Bundle exists for built-in theme " + theme);
		foreach (var (template, token) in AssetReferences(session))
			Assert.That(session.Tokens.ContainsKey(token), Is.True, theme + " template " + template + " references " + token);
	}

	[Test]
	public void OfflineTemplateAssetsAreIncludedInOutputBundle() {
		const string theme = "default";
		var session = new ThemeCatalog().CreateSession([theme], RenderEnvironment.Offline, RenderMode.ReadOnly);
		var assetPaths = session.Assets.Select(asset => asset.RelativePath).ToArray();
		foreach (var (template, token) in AssetReferences(session)) {
			Assert.That(session.Tokens.ContainsKey(token), Is.True, theme + " template " + template + " references " + token);
			Assert.That(assetPaths, Does.Contain(session.Tokens[token].ToString()), "Referenced offline asset is included in the bundle");
		}
	}

	[Test]
	public void OnlineRenderingUsesOwningThemeCdnWithoutThemeFiles([Values] bool specifyMissingThemesDirectory) {
		var missingDirectory = Path.Combine(Path.GetTempPath(), "localnotion-online-theme-tests-" + Guid.NewGuid().ToString("N"));
		var catalog = specifyMissingThemesDirectory ? new ThemeCatalog(new ThemeOptions { ThemesDirectory = missingDirectory }) : new ThemeCatalog();
		Assert.That(Directory.Exists(missingDirectory), Is.False);
		var result = new HtmlRenderer(catalog).Render(
			CreateDemo() with { Themes = ["default"] },
			new RenderOptions { Environment = RenderEnvironment.Online, AssetBaseUrl = "/.localnotion/render-assets" }
		);
		var parsed = new HtmlParser().ParseDocument(result.Html);
		var assetUrls = parsed.QuerySelectorAll("script[src], link[rel=stylesheet][href]")
			.Select(element => element.GetAttribute("src") ?? element.GetAttribute("href"))
			.ToArray();
		string[] defaultAssets = [
			"resources/bootstrap/bootstrap.min.css",
			"resources/datatables/datatables.min.css",
			"resources/prism/prism.css",
			"resources/local-notion/css/ln.css",
			"resources/local-notion/css/readonly.css",
			"resources/jquery/jquery-3.7.1.min.js",
			"resources/bootstrap/bootstrap.bundle.min.js",
			"resources/local-notion/js/ln.js",
			"resources/datatables/datatables.min.js",
			"resources/mathjax/es5/tex-mml-chtml.js",
			"resources/prism/prism.js",
			"resources/x/widgets.js"
		];
		const string cdnBaseUrl = "https://cdn.jsdelivr.net/gh/sphere10/cdn/local-notion/themes/";
		Assert.That(assetUrls, Is.EquivalentTo(defaultAssets.Select(path => cdnBaseUrl + "default/" + path)), "Every stylesheet and script must use its owning theme's CDN");
		Assert.That(parsed.QuerySelector("main").TextContent, Does.Contain("A page served entirely from memory."));
		Assert.That(result.Assets, Is.Empty, "Standalone online rendering requires no exported local assets");
		Assert.That(result.Html, Does.Not.Contain("render-assets"));
		Assert.That(result.Html, Does.Not.Contain("file://"));
		Assert.That(result.Html, Does.Not.Contain("{theme://"));
		Assert.That(Directory.Exists(missingDirectory), Is.False, "Rendering must not deploy the embedded themes to disk");
	}

	[Test]
	public void BuiltInTemplatesPreserveNumberedListStart() {
		Assert.That(_renderedDemo.Value.Html, Does.Contain("start=\"7\""));
	}

	[TestCaseSource(nameof(AssetRoutes))]
	public async Task RenderedAssetCanBeServedFromMemoryWithCorrectMimeTypeAndBytes(string url) {
		var memoryAssets = _renderedDemo.Value.Assets.ToDictionary(asset => "/render-assets/" + asset.RelativePath);
		using var client = new HttpClient(new MemoryAssetHandler(memoryAssets));
		using var response = await client.GetAsync("https://memory.test" + url);
		Assert.That(response.IsSuccessStatusCode, Is.True, "In-memory asset route " + url);
		var expected = memoryAssets[Uri.UnescapeDataString(url)];
		Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo(expected.ContentType));
		Assert.That(await response.Content.ReadAsByteArrayAsync(), Is.EqualTo(expected.Content.ToArray()));
	}

	[TestCaseSource(nameof(StaticAssets))]
	public void AssetBytesSurviveStaticFileOutput(string relativePath) {
		var asset = _renderedDemo.Value.Assets.Single(item => item.RelativePath == relativePath);
		var outputDirectory = Path.Combine(Path.GetTempPath(), "localnotion-asset-tests-" + Guid.NewGuid().ToString("N"));
		try {
			var destination = Path.Combine(outputDirectory, asset.RelativePath);
			Directory.CreateDirectory(Path.GetDirectoryName(destination));
			File.WriteAllBytes(destination, asset.Content.ToArray());
			Assert.That(File.ReadAllBytes(destination), Is.EqualTo(asset.Content.ToArray()));
		} finally {
			if (Directory.Exists(outputDirectory))
				Directory.Delete(outputDirectory, recursive: true);
		}
	}

	public static IEnumerable<string> BundledThemes() {
		var themes = new BuiltInThemeProvider();
		return themes.GetThemeNames().Where(theme => themes.ReadTheme(theme).ContainsKey(".config.json")).ToArray();
	}

	public static IEnumerable<TestCaseData> AssetRoutes() {
		return Regex.Matches(_renderedDemo.Value.Html, "(?:href|src)=\"(/render-assets/[^\"]+)\"")
			.Select(reference => reference.Groups[1].Value)
			.Distinct()
			.Select(url => new TestCaseData(url).SetName("RenderedAssetCanBeServedFromMemoryWithCorrectMimeTypeAndBytes(" + Path.GetFileName(url) + ")"));
	}

	public static IEnumerable<TestCaseData> StaticAssets() {
		return _renderedDemo.Value.Assets.Select(asset => new TestCaseData(asset.RelativePath).SetName("AssetBytesSurviveStaticFileOutput(" + asset.RelativePath + ")"));
	}

	private static IEnumerable<(string Template, string Token)> AssetReferences(ThemeSession session) {
		foreach (var (key, value) in session.Tokens.Where(item => item.Key.StartsWith("include://") && (item.Key.EndsWith(".html") || item.Key.EndsWith(".inc")))) {
			var text = value.ToString().Replace("{render_mode}", "readonly");
			foreach (Match reference in Regex.Matches(text, @"\{theme://([^{}]+)\}"))
				yield return (key, "theme://" + reference.Groups[1].Value);
		}
	}

	private static DocumentBlock CreateDemo() => new() {
		Title = "Standalone embedded renderer",
		Children = [
			new ParagraphBlock { Text = [new TextInline { Text = "A page served entirely from memory." }] },
			new CodeBlock { Language = CodeLanguage.CSharp, Code = "Console.WriteLine(42);" },
			new EquationBlock { Expression = "x^2 + y^2 = z^2" },
			new ListBlock { Type = ListType.Numbered, Start = 7, Items = [new ListItemBlock { Text = [new TextInline { Text = "Seventh item" }] }] }
		]
	};
}
