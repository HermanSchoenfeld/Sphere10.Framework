// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Verifies the kinds of block and value that have a form of their own: a heading of the fourth level, an embedded page of any
/// address, a link preview, a group, a place, and content of a kind the renderer does not know.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class BlockKindRenderingTests {

	/// <summary>Checks that a heading of the fourth level is a heading of its own, smaller than the third.</summary>
	[Test]
	public void AHeadingOfTheFourthLevelIsAHeadingOfItsOwn() {
		var heading = Render(new HeadingBlock {
			Metadata = new Metadata { Anchor = "fourth" },
			Level = 4,
			Text = [new TextInline { Text = "Fourth & last" }],
			Color = Color.Red
		}).QuerySelector("h4");
		Assert.That(heading.Id, Is.EqualTo("fourth"));
		Assert.That(heading.TextContent, Is.EqualTo("Fourth & last"));
		Assert.That(heading.ClassList, Does.Contain("fs-5"));
	}

	/// <summary>Checks that a heading of every level can open and close what is under it, with the heading as the title of the toggle.</summary>
	/// <param name="level">The level of the heading.</param>
	/// <param name="isOpen">Whether the heading starts open.</param>
	[Test]
	public void AHeadingOfEveryLevelCanToggle([Range(1, 4)] int level, [Values] bool isOpen) {
		var parsed = Render(new HeadingBlock {
			Level = level,
			Text = [new TextInline { Text = "Opens" }],
			IsToggleable = true,
			IsOpen = isOpen,
			Children = [new ParagraphBlock { Text = [new TextInline { Text = "Under the heading" }] }]
		});
		var button = parsed.QuerySelector(".accordion-button");
		Assert.That(button.QuerySelector("h" + level).TextContent, Is.EqualTo("Opens"));
		Assert.That(button.GetAttribute("aria-expanded"), Is.EqualTo(isOpen ? "true" : "false"));
		Assert.That(parsed.QuerySelector(".accordion-body").TextContent, Does.Contain("Under the heading"));
	}

	/// <summary>Checks that an online page frames an embedded page of any address, sandboxed, with its caption and the caption as its title.</summary>
	[Test]
	public void AnOnlinePageFramesAnEmbeddedPage() {
		var media = new MediaBlock {
			Metadata = new Metadata { Anchor = "embedded" },
			Type = MediaType.Embed,
			Url = "https://example.test/widget?a=1&b=2",
			Caption = [new TextInline { Text = "A \"quoted\" " }, new TextInline { Text = "caption", Style = new TextStyle { Bold = true } }]
		};
		var figure = Render(media, RenderEnvironment.Online).QuerySelector("figure#embedded");
		var frame = figure.QuerySelector(".ratio > iframe");
		Assert.That(frame.GetAttribute("src"), Is.EqualTo("https://example.test/widget?a=1&b=2"));
		Assert.That(frame.GetAttribute("title"), Is.EqualTo("A \"quoted\" caption"));
		Assert.That(frame.GetAttribute("loading"), Is.EqualTo("lazy"));

		// The embedded page runs in a sandbox, which keeps it from navigating the page that shows it.
		Assert.That(frame.GetAttribute("sandbox"), Does.Contain("allow-scripts").And.Not.Contain("allow-top-navigation"));
		Assert.That(figure.QuerySelector("figcaption b").TextContent, Is.EqualTo("caption"));
	}

	/// <summary>Checks that an offline page links to an embedded page instead of framing it.</summary>
	[Test]
	public void AnOfflinePageLinksToAnEmbeddedPage() {
		var media = new MediaBlock { Type = MediaType.Embed, Url = "https://example.test/widget", Caption = [new TextInline { Text = "A caption" }] };
		var figure = Render(media).QuerySelector("figure");
		Assert.That(figure.QuerySelector("iframe"), Is.Null);
		Assert.That(figure.QuerySelector("a").GetAttribute("href"), Is.EqualTo("https://example.test/widget"));
		Assert.That(figure.QuerySelector("a").TextContent, Is.EqualTo("https://example.test/widget"));
		Assert.That(figure.QuerySelector("figcaption").TextContent.Trim(), Is.EqualTo("A caption"));
	}

	/// <summary>Checks that an embedded page whose address a frame cannot show is content the renderer cannot show, in either environment.</summary>
	/// <param name="url">The address.</param>
	/// <param name="environment">The environment rendered for.</param>
	[Test]
	public void AnEmbeddedPageWithoutAWebAddressIsNotFramed(
		[Values("", "relative/page", "javascript:alert(1)", "file:///c:/page.html")] string url,
		[Values] RenderEnvironment environment
	) {
		var parsed = Render(new MediaBlock { Type = MediaType.Embed, Url = url }, environment);
		Assert.That(parsed.QuerySelector("iframe, a"), Is.Null);
		Assert.That(parsed.QuerySelector(".ln-unsupported"), Is.Not.Null);
	}

	/// <summary>Checks that a link preview is expressed as a bookmark: its address, title, description and image.</summary>
	[Test]
	public void ALinkPreviewIsABookmark() {
		var parsed = Render(new BookmarkBlock {
			Url = "https://example.test/pull/42",
			Title = "Fix the widget",
			Description = "example/repository",
			ImageUrl = "https://example.test/avatar.png"
		});
		Assert.That(parsed.QuerySelector("a.ln-bookmark").GetAttribute("href"), Is.EqualTo("https://example.test/pull/42"));
		Assert.That(parsed.QuerySelector(".ln-bookmark-title").TextContent, Is.EqualTo("Fix the widget"));
		Assert.That(parsed.QuerySelector(".ln-bookmark-description").TextContent, Is.EqualTo("example/repository"));
		Assert.That(parsed.QuerySelector(".ln-bookmark-image > img").GetAttribute("src"), Is.EqualTo("https://example.test/avatar.png"));
	}

	/// <summary>Checks that a group adds no markup of its own: its children render as if they stood where the group stands.</summary>
	/// <param name="mode">The mode rendered in.</param>
	[Test]
	public void AGroupIsATransparentContainer([Values] RenderMode mode) {
		VisualNode[] children = [
			new ParagraphBlock { Metadata = new Metadata { Anchor = "first" }, Text = [new TextInline { Text = "First" }] },
			new ParagraphBlock { Metadata = new Metadata { Anchor = "second" }, Text = [new TextInline { Text = "Second" }] }
		];
		var options = RendererTestData.CreateOptions() with { Mode = mode };
		var grouped = new HtmlRenderer().Render(new DocumentBlock { RenderFrame = false, Children = [new GroupBlock { Children = children }] }, options).Html;
		var ungrouped = new HtmlRenderer().Render(new DocumentBlock { RenderFrame = false, Children = children }, options).Html;
		Assert.That(grouped, Is.EqualTo(ungrouped));

		// The same holds for a group inside a group, and for the text of the document.
		var nested = new DocumentBlock { RenderFrame = false, Children = [new GroupBlock { Children = [new GroupBlock { Children = children }] }] };
		Assert.That(new HtmlRenderer().Render(nested, options).Html, Is.EqualTo(ungrouped));
		Assert.That(new TextRenderer().Render(nested), Is.EqualTo(new TextRenderer().Render(new DocumentBlock { RenderFrame = false, Children = children })));
	}

	/// <summary>Checks that a reader sees only the fallback text of a block of an unknown kind, and that its diagnostic stays in the page out of sight.</summary>
	[Test]
	public void AnUnknownBlockIsUnobtrusiveForAReader() {
		var parsed = Render(new UnsupportedBlock {
			Metadata = new Metadata { Anchor = "unknown" },
			Type = "seating_chart",
			FallbackText = "A seating chart",
			Diagnostic = "{\"type\":\"seating_chart\",\"seats\":[1,2]}"
		});
		var block = parsed.QuerySelector("#unknown.ln-unsupported");
		Assert.That(block.GetAttribute("data-ln-unsupported"), Is.EqualTo("seating_chart"));
		Assert.That(block.QuerySelector(".ln-unsupported-text").TextContent, Is.EqualTo("A seating chart"));

		// The diagnostic is whole, as text, in an element that a browser does not show.
		var diagnostic = block.QuerySelector(".ln-unsupported-diagnostic");
		Assert.That(diagnostic.HasAttribute("hidden"), Is.True);
		Assert.That(diagnostic.TextContent, Is.EqualTo("{\"type\":\"seating_chart\",\"seats\":[1,2]}"));
		Assert.That(block.Children.Where(child => !child.HasAttribute("hidden")).Select(child => child.TextContent), Is.EqualTo(new[] { "A seating chart" }));
		Assert.That(parsed.Body.TextContent, Does.Not.Contain("Unsupported Object"));
	}

	/// <summary>Checks that an unknown block without fallback text shows a reader nothing at all.</summary>
	[Test]
	public void AnUnknownBlockWithoutFallbackTextShowsNothing() {
		var block = Render(new UnsupportedBlock { Type = "hologram", Diagnostic = "{}" }).QuerySelector(".ln-unsupported");
		Assert.That(block.QuerySelector(".ln-unsupported-text").TextContent, Is.Empty);
		Assert.That(block.Children.Where(child => !child.HasAttribute("hidden")).Select(child => child.TextContent), Is.All.Empty);

		// The stylesheet takes the empty text out of the page.
		var session = new ThemeCatalog().CreateSession(["default"], RenderEnvironment.Offline, RenderMode.ReadOnly);
		Assert.That(session.Tokens["include://resources/local-notion/css/ln.css"].ToString(), Does.Contain(".ln-unsupported-text:empty { display: none; }"));
	}

	/// <summary>Checks that the stylesheet of Editable mode shows the diagnostic that a reader is spared.</summary>
	[Test]
	public void AnEditorSeesTheDiagnosticOfAnUnknownBlock() {
		var html = new HtmlRenderer().Render(
			new DocumentBlock { RenderFrame = false, Children = [new UnsupportedBlock { Type = "hologram", Diagnostic = "{\"type\":\"hologram\"}" }] },
			RendererTestData.CreateOptions() with { Mode = RenderMode.Editable }
		).Html;
		Assert.That(
			new HtmlParser().ParseDocument(html).QuerySelector(".ln-logical-entity .ln-unsupported-diagnostic").TextContent,
			Is.EqualTo("{\"type\":\"hologram\"}")
		);
		var session = new ThemeCatalog().CreateSession(["default"], RenderEnvironment.Offline, RenderMode.Editable);
		Assert.That(session.Tokens["include://resources/local-notion/css/editable.css"].ToString(), Does.Contain(".ln-unsupported > .ln-unsupported-diagnostic[hidden]"));
	}

	/// <summary>Checks that a place shows its name and address, carries its coordinates, and shows nothing for what it does not have.</summary>
	[Test]
	public void APlaceShowsItsNameAndAddress() {
		var cell = RenderValue(new PlaceValue { Name = "Town <hall>", Address = "1 Main Street & Co", Latitude = -33.8688, Longitude = 151.2093 });
		var place = cell.QuerySelector(".ln-place");
		Assert.That(place.QuerySelector(".ln-place-name").TextContent, Is.EqualTo("Town <hall>"));
		Assert.That(place.QuerySelector(".ln-place-address").TextContent, Is.EqualTo("1 Main Street & Co"));
		Assert.That(place.GetAttribute("data-ln-latitude"), Is.EqualTo("-33.8688"));
		Assert.That(place.GetAttribute("data-ln-longitude"), Is.EqualTo("151.2093"));

		// A place that is only an address has an empty name, which the stylesheet takes out together with the comma.
		var address = RenderValue(new PlaceValue { Address = "Somewhere" }).QuerySelector(".ln-place");
		Assert.That(address.QuerySelector(".ln-place-name").TextContent, Is.Empty);
		Assert.That(address.GetAttribute("data-ln-latitude"), Is.Empty);
		Assert.That(address.TextContent, Is.EqualTo("Somewhere"));
	}

	/// <summary>Renders a visual on its own and parses the result.</summary>
	/// <param name="node">The visual.</param>
	/// <param name="environment">The environment rendered for.</param>
	private static IDocument Render(VisualNode node, RenderEnvironment environment = RenderEnvironment.Offline)
		=> new HtmlParser().ParseDocument(
			new HtmlRenderer().Render(
				new DocumentBlock { RenderFrame = false, Children = [node] },
				RendererTestData.CreateOptions() with { Environment = environment }
			).Html
		);

	/// <summary>Renders a value as the one cell of a database without views, and returns the cell.</summary>
	/// <param name="value">The value.</param>
	private static IElement RenderValue(VisualValue value)
		=> Render(new DatabaseBlock { Columns = [new DatabaseColumn { Label = "Value" }], Rows = [new DatabaseRow { Cells = [value] }] }).QuerySelector("tbody td");
}
