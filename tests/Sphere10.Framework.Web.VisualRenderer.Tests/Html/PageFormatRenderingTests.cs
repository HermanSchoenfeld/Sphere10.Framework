// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Verifies that a page says how its author formatted the whole of it (as wide as the window or as a document, in small text, in a font of
/// its own), that
/// the default theme draws each of them, that a theme can keep one width for every page, and that a page without a format renders as it
/// did before those members existed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PageFormatRenderingTests {
	private static readonly string[] FormatClasses = ["ln-page-full-width", "ln-page-normal-width", "ln-page-small-text", "ln-page-font-serif", "ln-page-font-mono"];

	/// <summary>Checks that a page without a format has the classes it always had, with no space more between them.</summary>
	[Test]
	public void APageWithoutAFormatRendersAsBefore() {
		var content = RenderContent(new Page { Title = "Plain" });
		Assert.That(content.ClassList.Intersect(FormatClasses), Is.Empty);

		// The template's own classes are followed directly by its colour includes, the first of which is empty in the default theme.
		Assert.That(content.GetAttribute("class"), Does.StartWith("ln-page-content pb-5  ln-color-"));
	}

	/// <summary>Checks the classes that a page gets from each part of its format, in both render modes.</summary>
	/// <param name="fullWidth">Whether the page is as wide as the window or as a document, or null when its source does not say.</param>
	/// <param name="smallText">Whether the text of the page is small.</param>
	/// <param name="font">The font of the page.</param>
	/// <param name="expected">The expected format classes, in their order.</param>
	[TestCase(true, false, PageFont.Default, new[] { "ln-page-full-width" })]
	[TestCase(false, false, PageFont.Default, new[] { "ln-page-normal-width" })]
	[TestCase(null, true, PageFont.Default, new[] { "ln-page-small-text" })]
	[TestCase(null, false, PageFont.Serif, new[] { "ln-page-font-serif" })]
	[TestCase(null, false, PageFont.Mono, new[] { "ln-page-font-mono" })]
	[TestCase(false, true, PageFont.Mono, new[] { "ln-page-normal-width", "ln-page-small-text", "ln-page-font-mono" })]
	[TestCase(true, true, PageFont.Serif, new[] { "ln-page-full-width", "ln-page-small-text", "ln-page-font-serif" })]
	public void APageHasItsAuthoredFormat(bool? fullWidth, bool smallText, PageFont font, string[] expected) {
		foreach (var mode in new[] { RenderMode.ReadOnly, RenderMode.Editable }) {
			var content = RenderContent(new Page { Title = "Formatted", Width = Width(fullWidth), SmallText = smallText, Font = font }, mode: mode);
			Assert.That(content.ClassList.Intersect(FormatClasses), Is.EqualTo(expected), mode.ToString());

			// The classes follow the ones the template wrote, each after one space.
			Assert.That(content.GetAttribute("class"), Does.StartWith("ln-page-content pb-5 " + string.Join(" ", expected) + " "), mode.ToString());
		}
	}

	/// <summary>Checks that a theme whose token switches full width off keeps one width, and still shows the text as the author set it.</summary>
	[Test]
	public void AThemeThatKeepsOneWidthIgnoresFullWidth() {
		// A theme that holds nothing but the token.
		const string configuration = """{ "type": "html", "tokens": { "page_full_width": { "offline": "off", "online": "off" } } }""";
		var chain = new TokenThemeProvider(new BuiltInThemeProvider(), "one_width", configuration);
		var page = new Page { Title = "Wide in its source", Width = PageWidth.Full, SmallText = true, Font = PageFont.Mono, Themes = ["default", "one_width"] };
		var content = RenderContent(page, new ThemeCatalog(chain));
		Assert.That(content.ClassList.Intersect(FormatClasses), Is.EqualTo(new[] { "ln-page-small-text", "ln-page-font-mono" }));

		// A page that is known to be a document is left alone as well.
		Assert.That(RenderContent(page with { Width = PageWidth.Normal }, new ThemeCatalog(chain)).ClassList, Does.Not.Contain("ln-page-normal-width"));

		// The same page is as wide as the window without that theme.
		Assert.That(RenderContent(page with { Themes = ["default"] }, new ThemeCatalog(chain)).ClassList, Does.Contain("ln-page-full-width"));
	}

	/// <summary>Checks that the stylesheet of the default theme draws each class.</summary>
	[Test]
	public void TheDefaultThemeDrawsEachFormat() {
		var session = new ThemeCatalog().CreateSession(["default"], RenderEnvironment.Offline, RenderMode.ReadOnly);
		var styles = session.Tokens["include://resources/local-notion/css/ln.css"].ToString();
		Assert.That(styles, Does.Contain(".ln-page-full-width > .container { max-width: none;"));
		Assert.That(styles, Does.Contain(".ln-page-normal-width > .container { max-width: calc(708px + var(--bs-gutter-x, 1.5rem)); }"));
		Assert.That(styles, Does.Contain(".ln-page-small-text .ln-page-children { font-size: 0.875rem; }"));
		Assert.That(styles, Does.Contain(".ln-page-font-serif { font-family:").And.Contain(".ln-page-font-mono { font-family:"));
	}

	// The width of a page whose source says it is as wide as the window, as a document, or nothing (null).
	private static PageWidth Width(bool? fullWidth) => fullWidth switch {
		true => PageWidth.Full,
		false => PageWidth.Normal,
		null => PageWidth.Default
	};

	// The element that holds the content of a rendered page.
	private static IElement RenderContent(Page page, ThemeCatalog catalog = null, RenderMode mode = RenderMode.ReadOnly) {
		var renderer = catalog == null ? new HtmlRenderer() : new HtmlRenderer(catalog);
		var html = renderer.Render(page, RendererTestData.CreateOptions() with { Mode = mode }).Html;
		return new HtmlParser().ParseDocument(html).QuerySelector(".ln-page-content");
	}

	#region Inner Types

	// A link that holds one theme, which is its configuration alone.
	private sealed class TokenThemeProvider : ThemeProviderBase {
		private readonly string _theme;
		private readonly string _configuration;

		public TokenThemeProvider(IThemeProvider next, string theme, string configuration)
			: base(next) {
			_theme = theme;
			_configuration = configuration;
		}

		protected override IReadOnlyDictionary<string, byte[]> ReadOwnTheme(string name)
			=> name == _theme
				? new ReadOnlyDictionary<string, byte[]>(
					new Dictionary<string, byte[]>(StringComparer.Ordinal) { [".config.json"] = Encoding.UTF8.GetBytes(_configuration) }
				)
				: null;

		protected override IEnumerable<string> GetOwnThemeNames() => [_theme];
	}

	#endregion
}
