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
using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>Covers where online pages load their theme files from, and that no built-in theme depends on a CDN when a site hosts them itself.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class ThemeHostingTests {

	private const string BaseUrl = "/render-assets";

	private const string StyleSheet = "resources/local-notion/css/ln.css";

	private const string CmsScript = "resources/js/cms_post.js";

	private static readonly string[] _remoteServices = [
		"https://www.bitchute.com/embed/",
		"https://rumble.com/embed/",
		"https://player.vimeo.com/video/",
		"https://www.youtube.com/embed/",
		"https://www.youtube.com/watch?v=",
		"https://vimeo.com/",
		"https://www.bitchute.com/video/",
		"https://www.google.com/search?"
	];

	// The copyright notice at the top of the stylesheets and scripts names the company and the license, not a theme file.
	private static readonly string[] _copyrightNotice = [
		"All rights reserved. (https://sphere10.com)",
		"LICENSE or visit https://opensource.org/license/mit."
	];

	private static readonly string[] _ownResources = [
		"/local-notion/css/ln.css",
		"/local-notion/css/editable.css",
		"/local-notion/css/readonly.css",
		"/local-notion/js/ln.js",
		"/css/cms.css",
		"/js/cms_pre.js",
		"/js/cms_post.js",
		"/css/articles.css",
		"/js/articles.js",
		"/mermaid/mermaid.css",
		"/mermaid/mermaid-init.js"
	];

	private string _temporaryRoot;

	private ThemeCatalog _catalog;

	/// <summary>Gives each test an override directory of its own.</summary>
	[SetUp]
	public void SetUp() {
		// The directory is created by the tests that override a file.
		_temporaryRoot = Path.Combine(Path.GetTempPath(), "visual-renderer-theme-hosting-" + Guid.NewGuid().ToString("N"));
		_catalog = new ThemeCatalog(new ThemeOptions { ThemesDirectory = _temporaryRoot });
	}

	/// <summary>Removes the overrides of the test.</summary>
	[TearDown]
	public void TearDown() {
		// A test without overrides has nothing to remove.
		if (Directory.Exists(_temporaryRoot))
			Directory.Delete(_temporaryRoot, recursive: true);
	}

	/// <summary>Online pages keep using the themes' CDN addresses unless the host asks for something else.</summary>
	[Test]
	public void OnlinePagesUseTheCdnByDefault() {
		// Neither the options nor the session name a hosting.
		var session = _catalog.CreateSession(["cms"], RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl);
		Assert.That(new RenderOptions().ThemeHosting, Is.EqualTo(ThemeHosting.Cdn));
		Assert.That(session.Tokens["theme://" + StyleSheet].ToString(), Does.StartWith("https://cdn.jsdelivr.net/"));
		Assert.That(session.Assets, Is.Empty);
	}

	/// <summary>Every theme file of a locally hosted page comes from the asset base URL and is emitted with the page.</summary>
	[Test]
	public void LocallyHostedPageLoadsOnlyEmittedThemeFiles(
		[Values("default", "cms", "cms_articles", "cms_gallery", "cms_library")] string theme, [Values] RenderMode mode
	) {
		// Render an online page that hosts its own theme files.
		var result = Render(new DocumentBlock { Title = "Hosted", Themes = [theme] }, mode);
		var urls = ThemeUrls(result.Html);

		// Each address is one of the emitted files.
		var emitted = result.Assets.Select(asset => BaseUrl + "/" + asset.RelativePath).ToArray();
		Assert.That(urls, Is.Not.Empty);
		Assert.That(urls, Is.SubsetOf(emitted));
		Assert.That(result.Html, Does.Not.Contain("jsdelivr"));
	}

	/// <summary>Pages of different themes load a shared file from one address, so a site stores it and a browser fetches it once.</summary>
	[Test]
	public void ThemeSelectionsShareTheBundleOfACommonTheme() {
		// Three selections contain the default theme, and two of them the CMS theme.
		Write("custom/.config.json", """{"type":"html"}""");
		Write("custom/resources/custom.css", "body { color: rebeccapurple; }");
		var plain = Hosted("default");
		var cms = Hosted("cms");
		var decorated = Hosted("cms", "custom");

		// Their common files have common addresses.
		Assert.That(cms.Tokens["theme://" + StyleSheet], Is.EqualTo(plain.Tokens["theme://" + StyleSheet]));
		Assert.That(decorated.Tokens["theme://" + StyleSheet], Is.EqualTo(plain.Tokens["theme://" + StyleSheet]));
		Assert.That(decorated.Tokens["theme://" + CmsScript], Is.EqualTo(cms.Tokens["theme://" + CmsScript]));
		Assert.That(plain.Assets.Select(asset => asset.RelativePath), Is.SubsetOf(cms.Assets.Select(asset => asset.RelativePath)));
		Assert.That(Bundles(decorated), Has.Length.EqualTo(3));
	}

	/// <summary>A document whose parts select different themes emits each file once.</summary>
	[Test]
	public void DocumentOfSeveralThemesEmitsEachFileOnce() {
		// Nest a part that decorates the theme of its page.
		Write("custom/.config.json", """{"type":"html"}""");
		Write("custom/resources/custom.css", "body { color: rebeccapurple; }");
		var part = new DocumentBlock { RenderFrame = false, Themes = ["cms", "custom"], Children = [new ParagraphBlock { Text = [new TextInline { Text = "Part" }] }] };
		var document = new DocumentBlock { Title = "Hosted", Themes = ["cms"], Children = [part] };
		var result = Render(document);

		// The parts bring one copy of the files they share.
		Assert.That(result.Assets.Select(asset => asset.RelativePath), Is.Unique);
		Assert.That(result.Assets.Count(asset => asset.RelativePath.EndsWith("/" + StyleSheet, StringComparison.Ordinal)), Is.EqualTo(1));
		Assert.That(result.Assets.Count(asset => asset.RelativePath.EndsWith("/resources/custom.css", StringComparison.Ordinal)), Is.EqualTo(1));
	}

	/// <summary>An overridden file is the one the site serves, and only the bundle of its theme moves to another address.</summary>
	[Test]
	public void OverriddenFileIsServedAndMovesOnlyTheBundleOfItsTheme() {
		// Compare the addresses before and after an override of the same length.
		var original = Hosted("cms");
		var contents = Content(original, StyleSheet);
		var replacement = new string(' ', contents.Length - 1) + "}";
		Write("default/" + StyleSheet, replacement);
		var changed = Hosted("cms");

		// The changed content is never served under the address of the earlier content.
		Assert.That(changed.Tokens["theme://" + StyleSheet], Is.Not.EqualTo(original.Tokens["theme://" + StyleSheet]));
		Assert.That(changed.Tokens["theme://" + CmsScript], Is.EqualTo(original.Tokens["theme://" + CmsScript]));
		Assert.That(Content(changed, StyleSheet), Is.EqualTo(replacement));
	}

	/// <summary>A theme that replaces a file of another theme serves its own copy and leaves the bundle of the other theme whole.</summary>
	[Test]
	public void ThemeThatReplacesAFileServesItFromItsOwnBundle() {
		// The decoration owns one of the default theme's files.
		Write("custom/.config.json", """{"type":"html"}""");
		Write("custom/" + StyleSheet, "body { color: rebeccapurple; }");
		var plain = Hosted("default");
		var decorated = Hosted("default", "custom");

		// The other files keep their addresses, and the default bundle holds what it holds on every other page.
		Assert.That(Content(decorated, StyleSheet), Is.EqualTo("body { color: rebeccapurple; }"));
		Assert.That(decorated.Tokens["theme://resources/prism/prism.js"], Is.EqualTo(plain.Tokens["theme://resources/prism/prism.js"]));
		Assert.That(plain.Assets.Select(asset => asset.RelativePath), Is.SubsetOf(decorated.Assets.Select(asset => asset.RelativePath)));
	}

	/// <summary>A configured online address is not used by a site that hosts its themes, whatever the address is.</summary>
	[TestCase("https://custom.test/theme")]
	[TestCase("/themes/custom")]
	[TestCase("")]
	public void ConfiguredOnlineAddressIsNotUsedByALocallyHostedSite(string onlineUrl) {
		// The theme names an address of its own, a site-relative one or none.
		Write("custom/.config.json", """{"type":"html","online_url":"{url}"}""".Replace("{url}", onlineUrl));
		Write("custom/resources/icon.bin", "custom");
		var session = Hosted("custom");

		// Its file is emitted and addressed as such.
		Assert.That(session.Assets, Has.Count.EqualTo(1));
		Assert.That(session.Tokens["theme://resources/icon.bin"], Is.EqualTo(BaseUrl + "/" + session.Assets[0].RelativePath));
	}

	/// <summary>Two themes with the same files share one bundle, which the session lists once.</summary>
	[Test]
	public void ThemesWithTheSameFilesShareOneBundle() {
		// Each theme contributes a template of its own and the same resource.
		foreach (var theme in new[] { "first", "second" }) {
			Write(theme + "/.config.json", """{"type":"html"}""");
			Write(theme + "/" + theme + ".html", theme);
			Write(theme + "/resources/icon.bin", "shared");
		}
		var session = Hosted("first", "second");

		// A host can index the files by their path.
		Assert.That(session.Assets, Has.Count.EqualTo(1));
		Assert.That(session.Tokens["theme://resources/icon.bin"], Is.EqualTo(BaseUrl + "/" + session.Assets[0].RelativePath));
	}

	/// <summary>Local hosting changes where files come from and not which templates and tokens an online page uses.</summary>
	[Test]
	public void LocallyHostedPageIsStillAnOnlinePage() {
		// The theme distinguishes its environments.
		Write("custom/.config.json", """{"type":"html","tokens":{"Place":{"offline":"OFF","online":"ON"}}}""");
		Write("custom/example.offline.html", "offline");
		Write("custom/example.online.html", "online");
		var session = Hosted("custom");

		// The online variant and the online value are selected.
		Assert.That(session.GetTemplate("example"), Is.EqualTo("online"));
		Assert.That(session.Tokens["Place"], Is.EqualTo("ON"));
	}

	/// <summary>Offline pages already load emitted files, so the hosting of online pages does not concern them.</summary>
	[Test]
	public void OfflinePagesAreIndependentOfTheHosting([Values("default", "cms")] string theme) {
		// Compare both hostings of one offline page.
		var first = _catalog.CreateSession([theme], RenderEnvironment.Offline, RenderMode.ReadOnly, BaseUrl, ThemeHosting.Cdn);
		var second = _catalog.CreateSession([theme], RenderEnvironment.Offline, RenderMode.ReadOnly, BaseUrl, ThemeHosting.Local);

		// Their bundle and addresses are the same.
		Assert.That(second.Tokens, Is.EqualTo(first.Tokens));
		Assert.That(second.Assets.Select(asset => asset.RelativePath), Is.EqualTo(first.Assets.Select(asset => asset.RelativePath)));
		Assert.That(Bundles(second), Has.Length.EqualTo(1));
	}

	/// <summary>A snapshot keeps the sessions of the two hostings apart.</summary>
	[Test]
	public void SnapshotSeparatesTheHostings() {
		// Both sessions come from the cache of one snapshot.
		var snapshot = _catalog.CreateSnapshot();
		var cdn = snapshot.CreateSession(["default"], RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl);
		var local = snapshot.CreateSession(["default"], RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl, ThemeHosting.Local);
		Assert.That(cdn.Tokens["theme://" + StyleSheet].ToString(), Does.StartWith("https://cdn.jsdelivr.net/"));
		Assert.That(local.Tokens["theme://" + StyleSheet].ToString(), Does.StartWith(BaseUrl + "/assets/"));
		Assert.That(snapshot.CreateSession(["default"], RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl, ThemeHosting.Local), Is.SameAs(local));
	}

	/// <summary>An undefined hosting is rejected like an undefined environment or mode.</summary>
	[Test]
	public void UndefinedHostingIsRejected()
		=> Assert.That(
			() => _catalog.CreateSession(["default"], RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl, (ThemeHosting)99),
			Throws.TypeOf<ArgumentOutOfRangeException>()
		);

	/// <summary>The diagram runtime has no CDN address, so it keeps the address it has in the other hosting.</summary>
	[Test]
	public void MermaidRuntimeHasOneAddressInBothHostings() {
		// Render the same diagram for both hostings.
		var diagram = new CodeBlock { Code = "flowchart LR\n    A --> B", Language = CodeLanguage.Mermaid };
		var document = new DocumentBlock { Title = "Diagram", Themes = ["default"], Children = [diagram] };
		var cdn = new HtmlRenderer(_catalog).Render(document, new RenderOptions { Environment = RenderEnvironment.Online, AssetBaseUrl = BaseUrl });
		var local = Render(document);

		// Only the theme files of the page differ.
		var runtime = ThemeUrls(cdn.Html).Where(url => url.Contains("/resources/mermaid/", StringComparison.Ordinal)).ToArray();
		Assert.That(runtime, Has.Length.EqualTo(3));
		Assert.That(runtime, Is.SubsetOf(ThemeUrls(local.Html)));
	}

	/// <summary>What a built-in stylesheet refers to is emitted beside it, in an offline bundle and in the bundle of its theme.</summary>
	[Test]
	public void StyleSheetsReferToEmittedFiles(
		[Values("default", "cms", "cms_articles", "cms_gallery", "cms_library")] string theme, [Values] RenderEnvironment environment
	) {
		// Collect the relative addresses of every stylesheet.
		var session = _catalog.CreateSession([theme], environment, RenderMode.ReadOnly, BaseUrl, ThemeHosting.Local);
		var emitted = session.Assets.Select(asset => asset.RelativePath).ToHashSet(StringComparer.Ordinal);
		var references = session.Assets
			.Where(asset => asset.RelativePath.EndsWith(".css", StringComparison.Ordinal))
			.SelectMany(asset => Regex.Matches(Encoding.UTF8.GetString(asset.Content.Span), """url\(\s*["']?([^"')]+)""")
				.Select(match => (asset.RelativePath, Url: match.Groups[1].Value))
			)
			.Where(reference => !reference.Url.StartsWith("data:", StringComparison.Ordinal) && !reference.Url.StartsWith('#'))
			.ToArray();

		// Resolve each against its stylesheet, as a browser does.
		foreach (var (styleSheet, url) in references) {
			var resolved = new Uri(new Uri("https://host.test/" + styleSheet), url);
			Assert.That(resolved.Host, Is.EqualTo("host.test"), $"{styleSheet} loads {url}");
			Assert.That(emitted, Does.Contain(resolved.AbsolutePath.TrimStart('/')), $"{styleSheet} loads {url}");
		}
		if (theme != "default")
			Assert.That(references, Is.Not.Empty, "The CMS stylesheet loads its preloader image.");
	}

	/// <summary>A cover carries a text color, so a text color must not reset the size and position of its background image.</summary>
	[Test]
	public void TextColorsLeaveTheBackgroundAlone() {
		// Read the rules of the colors that are not background colors.
		var rules = Regex.Matches(Content(Hosted("default"), StyleSheet), """^\.ln-color-([a-z]+) \{([^}]*)\}""", RegexOptions.Multiline);
		Assert.That(rules, Has.Count.EqualTo(10));
		foreach (Match rule in rules)
			Assert.That(rule.Groups[2].Value, Does.Not.Contain("background"), rule.Groups[1].Value);
	}

	/// <summary>The built-in templates and stylesheets address theme files through their theme, so a site can host them. Remote services stay remote.</summary>
	[Test]
	public void BuiltInThemesHoldNoAddressOfTheirFiles() {
		// Read the templates and includes, and the stylesheets and scripts written for them. Vendored files are not ours to change.
		using var archive = EmbeddedThemes.OpenArchive();
		var addresses = new List<string>();
		Assert.That(archive.Entries.Select(entry => entry.FullName), Is.SupersetOf(new[] { "cms/resources/css/cms.css", "default/resources/local-notion/js/ln.js" }));
		foreach (var entry in archive.Entries.Where(entry => IsOwnSource(entry.FullName))) {
			using var reader = new StreamReader(entry.Open());
			var text = _remoteServices.Concat(_copyrightNotice).Aggregate(reader.ReadToEnd(), (value, service) => value.Replace(service, string.Empty));
			addresses.AddRange(Regex.Matches(text, """https?://(?!www\.w3\.org/)[^\s"'<>)]+""").Select(match => entry.FullName + ": " + match.Value));
		}
		Assert.That(addresses, Is.Empty);
	}

	/// <summary>The particles of a carousel and the icons of a store link load from where the site's other theme files load from.</summary>
	[TestCase("carousel_particles", "carousel_pre_end.inc", "resources/js/particles.min.js")]
	[TestCase("link_detect_appstores", "section_post.inc", "resources/img/windows.svg")]
	[TestCase("link_detect_appstores", "section_post.inc", "resources/img/google-play.svg")]
	public void DecorationLoadsItsFilesFromTheHostedThemes(string theme, string include, string resource) {
		// Expand the include the decoration contributes to its page.
		var local = Hosted("cms", theme);
		var cdn = _catalog.CreateSession(["cms", theme], RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl);
		Assert.That(local.Expand("{include://" + include + "}"), Does.Contain("\"" + local.Tokens["theme://" + resource] + "\""));
		Assert.That(local.Assets.Select(asset => BaseUrl + "/" + asset.RelativePath), Does.Contain(local.Tokens["theme://" + resource].ToString()));

		// The CDN page keeps loading it from the CDN.
		Assert.That(cdn.Expand("{include://" + include + "}"), Does.Match("\"https://cdn\\.jsdelivr\\.net/[^\"]+/" + Regex.Escape(resource) + "\""));
	}

	/// <summary>Whether an archive entry is a template, an include, or a stylesheet or script written for these themes.</summary>
	private static bool IsOwnSource(string name)
		=> name.EndsWith(".html", StringComparison.Ordinal) || name.EndsWith(".inc", StringComparison.Ordinal) ||
			_ownResources.Any(resource => name.EndsWith(resource, StringComparison.Ordinal));

	/// <summary>The addresses of the stylesheets and scripts of a page.</summary>
	private static string[] ThemeUrls(string html)
		=> new HtmlParser().ParseDocument(html).QuerySelectorAll("script[src], link[rel=stylesheet][href]")
			.Select(element => element.GetAttribute("src") ?? element.GetAttribute("href"))
			.ToArray();

	/// <summary>The distinct bundle folders of a session.</summary>
	private static string[] Bundles(ThemeSession session)
		=> session.Assets.Select(asset => string.Join('/', asset.RelativePath.Split('/').Take(2))).Distinct().ToArray();

	/// <summary>The text of the emitted file that a page loads for a theme file.</summary>
	private static string Content(ThemeSession session, string path)
		=> Encoding.UTF8.GetString(session.Assets.Single(asset => BaseUrl + "/" + asset.RelativePath == session.Tokens["theme://" + path].ToString()).Content.Span);

	/// <summary>A session of an online page that hosts its own theme files.</summary>
	private ThemeSession Hosted(params string[] themes)
		=> _catalog.CreateSession(themes, RenderEnvironment.Online, RenderMode.ReadOnly, BaseUrl, ThemeHosting.Local);

	/// <summary>Renders an online page that hosts its own theme files.</summary>
	private HtmlRenderResult Render(DocumentBlock document, RenderMode mode = RenderMode.ReadOnly)
		=> new HtmlRenderer(_catalog).Render(
			document,
			new RenderOptions { Environment = RenderEnvironment.Online, Mode = mode, AssetBaseUrl = BaseUrl, ThemeHosting = ThemeHosting.Local }
		);

	/// <summary>Writes an override.</summary>
	private void Write(string path, string contents) {
		// Override directories appear with their first file.
		var fullPath = Path.Combine(_temporaryRoot, path.Replace('/', Path.DirectorySeparatorChar));
		Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
		File.WriteAllText(fullPath, contents);
	}
}
