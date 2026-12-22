// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Verifies Editable mode. Every template has a variant that marks its entity, a render never falls back to the read-only
/// template, and the marks leave the structure and text of the read-only page as they are.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class EditableRenderingTests {

	/// <summary>The themes that between them define every template the renderer asks for.</summary>
	private static readonly string[] _themes = ["default", "header_cover"];

	/// <summary>The classes of an editable wrapper that do not start with the prefix of an entity mark.</summary>
	private static readonly string[] _wrapperClasses =
		["ln-bulleted-list", "ln-text", "ln-equation", "ln-youtube-embed", "ln-vimeo-embed", "ln-rumble-embed", "ln-bitchute-embed"];

	/// <summary>Checks that a template of the base themes has a variant in the editable folder, and that the variant marks an entity.</summary>
	/// <param name="template">The template's name.</param>
	[TestCaseSource(nameof(BaseTemplates))]
	public void EveryBaseTemplateHasAnEditableVariantThatMarksItsEntity(string template) {
		// Look the variant up as the renderer does, by its mode folder and its environment.
		var variant = FindEditableVariant(CreateSession(RenderEnvironment.Online), template, RenderEnvironment.Online);
		Assert.That(variant, Is.Not.Null, $"'.root/editable/{template}.html' is missing, so Editable mode renders '{template}' read-only.");

		// An embedded page is a presentation slot around a reference, and the reference inside it carries the mark.
		if (template != "embedded_page")
			Assert.That(variant, Does.Contain("ln-logical-entity"));
	}

	/// <summary>Checks that the templates an editable variant includes exist.</summary>
	/// <param name="theme">The theme that holds the variant.</param>
	/// <param name="path">The variant's path in the theme.</param>
	[TestCaseSource(nameof(EditableTemplates))]
	public void EveryEditableTemplateIncludesTemplatesThatExist(string theme, string path) {
		// The default theme completes the base theme, and every other theme is laid over it.
		var themes = theme == ".root" ? new[] { "default" } : ["default", theme];
		var session = new ThemeCatalog().CreateSession(themes, RenderEnvironment.Online, RenderMode.Editable);

		// An include that does not resolve throws when the template is rendered.
		var includes = Regex.Matches(session.Tokens["include://" + path].ToString(), @"\{(include://[^{}]+)\}").Select(match => match.Groups[1].Value);
		Assert.That(includes.Where(include => !session.Tokens.ContainsKey(include)), Is.Empty);
	}

	/// <summary>Checks that an editable render takes every template it asks for from the editable folder.</summary>
	/// <param name="environment">The environment rendered for.</param>
	[Test]
	public void AnEditableRenderNeverFallsBackToAReadOnlyTemplate([Values] RenderEnvironment environment) {
		// Record what the pages ask for. Together they hold every kind of visual, and the composed pages ask for the templates they are made of.
		var renderer = new RecordingRenderer();
		foreach (var page in CreatePages().Concat(ComposedPageTestData.CreatePages()))
			renderer.Render(page, new RenderOptions { Mode = RenderMode.Editable, Environment = environment });

		// Nothing in the base themes goes unrendered, except the property template that the renderer never asks for.
		Assert.That(renderer.Requested, Is.SupersetOf(BaseTemplates().Where(template => template != "property")));

		// Each of them has an editable variant.
		var session = CreateSession(environment);
		Assert.That(renderer.Requested.Where(template => FindEditableVariant(session, template, environment) == null), Is.Empty);
	}

	/// <summary>Checks that the marks of an editable page change neither its structure nor its text.</summary>
	/// <param name="page">The index of the page.</param>
	/// <param name="environment">The environment rendered for.</param>
	[Test]
	public void AnEditablePageHasTheStructureAndTextOfTheReadOnlyPage([Range(0, 3)] int page, [Values] RenderEnvironment environment) {
		// Styles and scripts rely on the structure. Tabs find their panels among their children, and breadcrumbs put dividers between siblings.
		var document = CreatePages()[page];
		var readOnly = new HtmlRenderer().Render(document, new RenderOptions { Environment = environment }).Html;
		var editable = new HtmlRenderer().Render(document, new RenderOptions { Mode = RenderMode.Editable, Environment = environment }).Html;
		Assert.That(RemoveEntityMarks(editable), Is.EqualTo(RemoveEntityMarks(readOnly)));
	}

	/// <summary>Checks that the marks do not come between elements that a style or a script finds through their parent.</summary>
	/// <param name="selector">The selector that the style or script uses.</param>
	[TestCase(".breadcrumb > .breadcrumb-item + .breadcrumb-item")]
	[TestCase("[data-ln-tabs] > [data-ln-tab] > [data-ln-tab-label]")]
	[TestCase(".ln-tab-label > .ln-icon-emoji")]
	[TestCase(".ln-bookmark > .ln-bookmark-image > img")]
	[TestCase(".ln-bookmark-block > figcaption")]
	[TestCase(".ln-code-block > pre > code")]
	[TestCase(".ln-cover > .ln-cover-content")]
	[TestCase("table.ln-database > tbody > tr > td")]
	[TestCase(".row[data-ln-column-weights] > [class^='col']")]
	[TestCase(".ln-table-scroll > table")]
	[TestCase(".ln-database-view-tabs[data-ln-tabs] > .ln-database-view[data-ln-tab] > .ln-database-view-label[data-ln-tab-label]")]
	[TestCase(".ln-database-view > .ln-database-view-content")]
	[TestCase("table.ln-database-table > tbody.ln-database-table-group > tr > td")]
	[TestCase(".ln-database-card > .ln-database-card-cover > img")]
	[TestCase(".ln-database-card-title a")]
	[TestCase(".ln-database-board-column > .ln-database-board-cards")]
	[TestCase(".ln-database-list > .ln-database-list-item > .ln-database-list-title")]
	[TestCase("[data-ln-database-live] > script[type='application/json']")]
	[TestCase("[data-ln-database-live] > .ln-database-canvas")]
	[TestCase(".ln-database-dashboard-row > .ln-database-widget")]
	[TestCase("[id^='typed-strings-'] > p")]
	[TestCase(".carousel[data-ln-slides] .carousel-item > .ln-slide-content")]
	public void AnEditablePageMatchesTheSelectorsOfItsStylesAndScripts(string selector) {
		// The second page has the group of the header_cover theme, and otherwise the same visuals as the first.
		var document = CreatePages()[1];
		var readOnly = CountMatches(RenderMode.ReadOnly);
		var editable = CountMatches(RenderMode.Editable);

		// A selector that matches nothing in the read-only page would compare nothing.
		Assert.That(readOnly, Is.GreaterThan(0));
		Assert.That(editable, Is.EqualTo(readOnly));

		// The matches of the selector in the page rendered in a mode.
		int CountMatches(RenderMode mode)
			=> new HtmlParser().ParseDocument(new HtmlRenderer().Render(document, new RenderOptions { Mode = mode }).Html).QuerySelectorAll(selector).Length;
	}

	/// <summary>Checks that the mark of an inline puts no space around it that the read-only page does not have.</summary>
	/// <param name="inline">The inline.</param>
	[TestCaseSource(nameof(CreateInlines))]
	public void AnEditableInlineKeepsTheSpacingOfTheReadOnlyOne(object inline) {
		// The brackets touch the inline, so a space between them and it shows on the page.
		var paragraph = new Paragraph { Content = ["[", inline, "]"] };
		Assert.That(RenderText(RenderMode.Editable), Is.EqualTo(RenderText(RenderMode.ReadOnly)));

		// The text as a browser shows it, with each run of spaces as one.
		string RenderText(RenderMode mode)
			=> Regex.Replace(
				new HtmlParser().ParseDocument(new HtmlRenderer().RenderSnippet(paragraph, new RenderOptions { Mode = mode }).Html).QuerySelector("p").TextContent,
				@"\s+",
				" "
			).Trim();
	}

	/// <summary>Checks that a frame's title is the plain text of its caption in both modes. Only an online page has the frame of a video.</summary>
	/// <param name="mode">The mode rendered in.</param>
	/// <param name="provider">The video's provider, or none for a PDF.</param>
	/// <param name="altText">The media's own plain text.</param>
	[Test]
	public void TheTitleOfAFrameIsPlainText(
		[Values] RenderMode mode,
		[Values(EmbedProvider.None, EmbedProvider.YouTube, EmbedProvider.Vimeo, EmbedProvider.Rumble, EmbedProvider.BitChute)] EmbedProvider provider,
		[Values("", "Plain & short")] string altText
	) {
		// A rendered caption is markup, which ends the attribute it is written into.
		var media = (provider == EmbedProvider.None ? (Media)new Pdf() : new Video()) with {
			Provider = provider,
			ProviderId = "id",
			Url = "https://example.test/media",
			Alt = altText,
			Caption = new RichText { Content = ["A \"quoted\" ", new Bold { Content = ["caption"] }] }
		};
		var html = new HtmlRenderer().RenderSnippet(media, new RenderOptions { Mode = mode, Environment = RenderEnvironment.Online }).Html;
		var parsed = new HtmlParser().ParseDocument(html);

		// The title is the plain text and the caption below the frame keeps its formatting.
		Assert.That(parsed.QuerySelector("iframe").GetAttribute("title"), Is.EqualTo(altText.Length > 0 ? altText : "A \"quoted\" caption"));
		Assert.That(parsed.QuerySelector("figcaption b").TextContent, Is.EqualTo("caption"));
	}

	/// <summary>The names of the templates the base themes define.</summary>
	public static string[] BaseTemplates()
		=> ReadTemplatePaths()
			.Where(path => Regex.IsMatch(path, @"^(\.root|default)/[^/]+\.html$"))
			.Select(path => Regex.Replace(path[(path.IndexOf('/') + 1)..], @"(\.online|\.offline)?\.html$", string.Empty))
			.Distinct()
			.ToArray();

	/// <summary>The theme of each editable template and its path in the theme.</summary>
	public static string[][] EditableTemplates()
		=> ReadTemplatePaths()
			.Select(path => path.Split('/', 2))
			.Where(parts => parts[1].StartsWith("editable/", StringComparison.Ordinal))
			.ToArray();

	/// <summary>One inline of each kind and style: plain text is a string.</summary>
	public static object[] CreateInlines()
		=> [
			"plain",
			new Bold { Content = ["bold"] },
			new Italic { Content = ["italic"] },
			new Strikethrough { Content = ["strike"] },
			new Underline { Content = ["underline"] },
			new Code { Content = ["code"] },
			new Highlight { Color = Color.Blue, Content = ["colored"] },
			new Link { Url = "https://example.test", Content = ["link"] },
			new Equation { Expression = "x^2" },
			new Person { Name = "Example user", Email = "person@example.test" },
			new Date { Start = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero) },
			new Badge { Text = "badge", Color = Color.Green },
			new Reference { Label = "Emoji", Url = "/emoji", Icon = "⭐", Indicator = true },
			new Reference { Label = "Image", Url = "/image", Icon = "https://example.test/icon.png" }
		];

	/// <summary>The paths of the templates the assembly embeds.</summary>
	private static string[] ReadTemplatePaths() {
		// Each theme names its files by their path inside it.
		var themes = new BuiltInThemeProvider();
		return themes.GetThemeNames()
			.SelectMany(theme => themes.ReadTheme(theme).Keys.Select(path => theme + "/" + path))
			.Where(path => path.EndsWith(".html", StringComparison.Ordinal))
			.ToArray();
	}

	/// <summary>Creates the editable session that the base templates are looked up in.</summary>
	/// <param name="environment">The environment of the session.</param>
	private static ThemeSession CreateSession(RenderEnvironment environment)
		=> new ThemeCatalog().CreateSession(_themes, environment, RenderMode.Editable);

	/// <summary>Finds the text of a template's editable variant, or null when it has none.</summary>
	/// <param name="session">The session to look in.</param>
	/// <param name="template">The template's name.</param>
	/// <param name="environment">The environment of the session.</param>
	private static string FindEditableVariant(ThemeSession session, string template, RenderEnvironment environment) {
		// The variant for the environment comes first.
		var name = environment == RenderEnvironment.Offline ? "offline" : "online";
		return session.Tokens.TryGetValue($"include://editable/{template}.{name}.html", out var variant) ||
			session.Tokens.TryGetValue($"include://editable/{template}.html", out variant)
			? variant.ToString()
			: null;
	}

	/// <summary>Returns a page's body without the marks of its entities, for comparison with the read-only page.</summary>
	/// <param name="html">The page.</param>
	private static string RemoveEntityMarks(string html) {
		// Comments differ between the modes and are not part of the page.
		var document = new HtmlParser().ParseDocument(html);
		foreach (var comment in document.Descendants<IComment>().ToArray())
			comment.Remove();

		// Around a cover title the mark also fills the cover and centres the title in it. The header_cover theme marks its own group instead.
		foreach (var mark in document.Body.QuerySelectorAll(".ln-logical-cover-title:not(.ln-cover-content)").ToArray())
			mark.Replace(mark.ChildNodes.ToArray());

		// An entity is marked by classes and by an identifier of its own.
		foreach (var element in document.Body.QuerySelectorAll("*").ToArray()) {
			var marks = element.ClassList.Where(name => name.StartsWith("ln-logical-", StringComparison.Ordinal) || _wrapperClasses.Contains(name));
			element.ClassList.Remove(marks.ToArray());
			if (string.IsNullOrWhiteSpace(element.ClassName))
				element.RemoveAttribute("class");
			if (string.IsNullOrEmpty(element.Id) || Regex.IsMatch(element.Id, "^(editor|obj)-"))
				element.RemoveAttribute("id");
		}

		// A block or span that has nothing left was only there to carry the mark.
		foreach (var element in document.Body.QuerySelectorAll("div, span").Where(element => element.Attributes.Length == 0).ToArray())
			element.Replace(element.ChildNodes.ToArray());
		return Regex.Replace(document.Body.InnerHtml, @"\s+", string.Empty);
	}

	/// <summary>Creates the pages that between them hold every kind of visual and every kind of page header.</summary>
	private static Page[] CreatePages() {
		// The four headers are the combinations of a cover and an icon that choose different templates.
		var page = RendererTestData.CreateDocument();
		page = page with { Children = [.. page.Children, .. CreateVisuals()] };
		var image = "https://example.test/icon.png";
		return [
			page,
			page with { Icon = image, Themes = _themes },
			page with { Cover = null, TitleOnCover = false, Children = [] },
			page with { Cover = null, TitleOnCover = false, Icon = image, Children = [] }
		];
	}

	/// <summary>Creates the visuals that the shared test document does not hold.</summary>
	private static Block[] CreateVisuals()
		=> [
			new Heading { Level = 1, Content = ["First"] },
			new Heading { Level = 3, Content = ["Third"], Toggleable = true, Open = true },
			new Paragraph {
				Content = [
					new Code { Content = ["Code"] },
					new Highlight { Color = Color.Red, Content = ["Colored"] },
					new Badge { Text = "Badge", Color = Color.Green }
				]
			},
			new Tabs {
				Children = [
					new Tab { Title = "One", Icon = "⭐", Children = [CreateParagraph("First panel")] },
					new Tab { Title = "Two", Children = [CreateParagraph("Second panel")] }
				]
			},
			new CodeBlock { Language = CodeLanguage.Mermaid, Code = "graph TD; A-->B;", Caption = new RichText { Content = ["A diagram"] } },
			new Bookmark {
				Url = "https://example.test/article",
				Title = "Article",
				Description = "About the article",
				Image = "https://example.test/preview.png",
				Icon = "https://example.test/favicon.png",
				Caption = new RichText { Content = ["A bookmark"] }
			},
			new Video { Url = "https://example.test/video.mp4" },
			new Embed { Provider = EmbedProvider.Vimeo, ProviderId = "vimeo" },
			new Embed { Provider = EmbedProvider.Rumble, ProviderId = "rumble" },
			new Embed { Provider = EmbedProvider.BitChute, ProviderId = "bitchute" },
			new ReferenceBlock {
				Embedded = true,
				Label = "Contained page", Url = "/contained", Icon = "📚", Indicator = true
			},
			new Database {
				Properties = [new Property { Label = "Choice" }],
				Records = [
					new Record {
						SourceId = "row",
						Values = [new ChoiceValue { Choices = [new Choice { Label = "Chosen", Color = Color.Green }] }]
					}
				]
			},
			.. Enumerable.Range(1, 12).Select(count => new Columns {
				Children = Enumerable.Range(1, count).Select(column => new Column { Children = [CreateParagraph($"Column {column}")] }).ToArray()
			}),
			new Heading { Level = 4, Content = ["Fourth"] },
			.. Enumerable.Range(1, 4).Select(level => new TypedText {
				Level = level,
				Phrases = [new Phrase { Content = ["Typed ", new Bold { Content = ["first"] }] }, new Phrase { Content = ["Typed second"] }]
			}),
			new Carousel {
				Slides = [
					new Slide { Title = "Pictured", Background = "https://example.test/slide.webp", Children = [CreateParagraph("Pictured slide")] },
					new Slide { Title = "Plain", Children = [CreateParagraph("Plain slide")] }
				]
			},
			.. FormTestData.CreateVisualForms(),
			new Columns {
				Children = [new Column { Width = 1, Children = [CreateParagraph("Narrow")] }, new Column { Width = 2, Children = [CreateParagraph("Wide")] }]
			},
			new Table {
				ColumnCount = 2,
				Columns = [new TableColumn { Width = 120 }, new TableColumn()],
				Rows = [
					new TableRow {
						Cells = [new TableCell { Content = ["Sized"] }, new TableCell { Content = ["Automatic"] }]
					}
				]
			},
			new Embed { Url = "https://example.test/embedded", Caption = new RichText { Content = ["An embedded page"] } },
			CreateDatabaseWithViews()
		];

	/// <summary>Creates a database with a view of every layout and one that shows no rows, so that every template of a view is asked for.</summary>
	private static Database CreateDatabaseWithViews() {
		var database = DatabaseViewTestData.CreateDatabase();
		return database with { Views = [.. database.Views, new View { Key = "nothing", Name = "Nothing", Layout = ViewLayout.List, Rows = [] }] };
	}

	/// <summary>Creates a paragraph of plain text.</summary>
	/// <param name="text">The text.</param>
	private static Paragraph CreateParagraph(string text)
		=> new() { Content = [text] };

	#region Inner Types

	/// <summary>Records the templates a render asks for.</summary>
	private sealed class RecordingRenderer : HtmlRenderer {

		/// <summary>The templates asked for so far. Each render works on a copy of the renderer, which shares this set.</summary>
		public HashSet<string> Requested { get; } = [];

		/// <summary>Records the template and fetches it.</summary>
		/// <param name="widgetName">The template's name.</param>
		/// <param name="fileExt">The template's extension.</param>
		protected override string FetchTemplate(string widgetName, string fileExt) {
			// A template asked for twice is one template.
			Requested.Add(widgetName);
			return base.FetchTemplate(widgetName, fileExt);
		}
	}

	#endregion
}
