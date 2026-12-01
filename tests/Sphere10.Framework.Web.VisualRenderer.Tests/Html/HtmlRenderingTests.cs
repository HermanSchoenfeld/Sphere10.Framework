// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Parallelizable(ParallelScope.Children)]
public class HtmlRenderingTests {
	private string _html = null;
	private IDocument _document = null;

	[SetUp]
	public void SetUp() {
		_html = new HtmlRenderer().Render(RendererTestData.CreateDocument(), RendererTestData.CreateOptions()).Html;
		_document = new HtmlParser().ParseDocument(_html);
	}

	[Test]
	public void PageMetadataPreservesTitleAndExplicitOccurrenceAnchor() {
		Assert.That(_document.Title, Is.EqualTo("Standalone <renderer>"));
		Assert.That(_document.QuerySelector("#explicit-anchor"), Is.Not.Null);
		Assert.That(_document.QuerySelector("#source-object"), Is.Null, "Source identity must not replace an explicit occurrence anchor.");
	}

	[Test]
	public void TrustedMarkupRendersAsHtml() {
		Assert.That(_document.QuerySelector("#trusted-content")?.TextContent, Is.EqualTo("Trusted"));
	}

	[TestCase("<DIV DATA-original = 'unchanged'><INPUT checked>\r\n\t<span>  exact spacing  </span></DIV>")]
	[TestCase("<TABLE><TR><TD>Keep original table markup</TD></TR></TABLE>")]
	public void RawHtmlRetainsOriginalMarkupWithoutDocumentNormalization(string markup) {
		var document = new DocumentBlock {
			Title = "Raw markup preservation",
			RenderFrame = true,
			Children = [new RawHtmlBlock { Html = markup }]
		};
		var html = new HtmlRenderer().Render(document, RendererTestData.CreateOptions()).Html;
		Assert.That(html, Does.Contain(markup), "Rendering must preserve raw markup, attribute spelling, quotes and whitespace without reparsing the document.");
	}

	[Test]
	public void TemplateTokensInUserTextRemainLiteral() {
		Assert.That(_document.Body.TextContent, Does.Contain("{title}"));
	}

	[Test]
	public void StructuralTemplateTokensAreExpanded() {
		Assert.That(_html, Does.Not.Contain("{children}").And.Not.Contain("{page_content}"));
	}

	[Test]
	public void TableHeaderCellsRender() {
		Assert.That(_document.QuerySelectorAll("table th"), Is.Not.Empty);
	}

	[Test]
	public void DatabaseValuesTraverseNestedComputedAndCompoundValues() {
		Assert.That(_document.Body.TextContent, Does.Contain("Nested value"));
	}

	[Test]
	public void UnsupportedDatabaseValuesRenderTheirDiagnostic() {
		Assert.That(_document.Body.TextContent, Does.Contain("Unknown property diagnostic"));
	}

	[Test]
	public void BlockPresentedPropertyReferencesKeepParagraphWrapper() {
		Assert.That(_document.QuerySelector("td p a[href='https://example.test/row']"), Is.Not.Null);
	}

	[Test]
	public void CheckedBlocksAndBooleanPropertiesRenderAsChecked() {
		Assert.That(_document.QuerySelectorAll("input[checked]").Length, Is.GreaterThanOrEqualTo(2));
	}

	[Test]
	public void ResolvedLinksRetainTheirDestinationAnchor() {
		Assert.That(_document.QuerySelector("a[href='https://example.test/page#destination']"), Is.Not.Null);
	}

	[Test]
	public void AvailableEmptyDestinationRemainsCurrentDocumentLink() {
		Assert.That(_document.QuerySelector("a[href='']")?.TextContent, Does.Contain("Self reference"));
	}

	/// <summary>An online page embeds the player of a video provider.</summary>
	[Test]
	public void VideoProviderUsesItsEmbedDestination() {
		// The fixture's page is an offline one, so render it online.
		var options = new RenderOptions { AssetBaseUrl = RendererTestData.CreateOptions().AssetBaseUrl, Environment = RenderEnvironment.Online };
		var document = new HtmlParser().ParseDocument(new HtmlRenderer().Render(RendererTestData.CreateDocument(), options).Html);

		// The player and the post load from their services.
		Assert.That(document.QuerySelector("iframe[src='https://www.youtube.com/embed/video-123']"), Is.Not.Null);
		Assert.That(document.QuerySelector("blockquote.twitter-tweet a[href='https://twitter.com/example/status/1']"), Is.Not.Null);
	}

	/// <summary>An offline page is marked on its body, which is what hides the searches that need the site's web address, and an online page is not.</summary>
	[TestCase("default")]
	[TestCase("cms")]
	public void OnlyAnOfflinePageIsMarkedOffline(string theme) {
		// Render the same page for both environments.
		var document = new DocumentBlock { Title = "Marked", RenderFrame = true, Children = [] };
		string Body(RenderEnvironment environment)
			=> new HtmlParser().ParseDocument(new HtmlRenderer().Render(document, new RenderOptions { Themes = [theme], Environment = environment }).Html).Body.ClassName;

		// The mark is there only offline, and the base stylesheet hides both searches under it.
		Assert.That(Body(RenderEnvironment.Offline).Split(' '), Does.Contain("ln-offline"));
		Assert.That(Body(RenderEnvironment.Online).Split(' '), Does.Not.Contain("ln-offline"));
		using var archive = EmbeddedThemes.OpenArchive();
		using var reader = new StreamReader(archive.GetEntry("default/resources/local-notion/css/ln.css").Open());
		Assert.That(reader.ReadToEnd(), Does.Contain(".ln-offline .ln-articles-search, .ln-offline .ln-library-search { display: none; }"));
	}

	/// <summary>An offline page loads nothing from a video or social service. It shows the address as a link and keeps the caption.</summary>
	[TestCase(EmbedProvider.YouTube, "https://www.youtube.com/watch?v=abc-123")]
	[TestCase(EmbedProvider.Vimeo, "https://vimeo.com/abc-123")]
	[TestCase(EmbedProvider.Rumble, "https://rumble.com/embed/abc-123/")]
	[TestCase(EmbedProvider.BitChute, "https://www.bitchute.com/video/abc-123/")]
	[TestCase(EmbedProvider.Twitter, "https://twitter.com/example/status/1")]
	public void AnOfflinePageLinksToAnEmbed(EmbedProvider provider, string address) {
		// Render one embed with a caption in the default, offline environment.
		var block = new MediaBlock {
			Type = MediaType.Embed,
			Provider = provider,
			ProviderId = "abc-123",
			Url = "https://twitter.com/example/status/1",
			Caption = [new TextInline { Text = "Embed caption" }]
		};
		var html = new HtmlRenderer().Render(new DocumentBlock { Title = "Offline embed", RenderFrame = true, Children = [block] }, RendererTestData.CreateOptions()).Html;
		var document = new HtmlParser().ParseDocument(html);

		// The link names the address, and no frame or widget is left.
		var link = document.QuerySelector("figure.ln-embed-offline a");
		Assert.That(link?.GetAttribute("href"), Is.EqualTo(address));
		Assert.That(link?.TextContent, Is.EqualTo(address));
		Assert.That(document.QuerySelector("figure.ln-embed-offline figcaption")?.TextContent, Does.Contain("Embed caption"));
		Assert.That(document.QuerySelector("iframe"), Is.Null);
		Assert.That(document.QuerySelector("blockquote.twitter-tweet"), Is.Null);
	}

	[Test]
	public void NumberedListsRetainStartValue() {
		Assert.That(_document.QuerySelector("ol[start='4']"), Is.Not.Null);
	}

	[Test]
	public void OrdinaryCoverUrlRemainsUnchanged() {
		Assert.That(_document.QuerySelector(".ln-cover").GetAttribute("style"), Is.EqualTo("background-image:url('https://example.test/cover.png')"));
	}

	[Test]
	public void CoverUrlEscapesCssStringDelimitersWithoutDoubleEncodingPercentSequences() {
		DocumentBlock document = new DocumentBlock { CoverUrl = "https://example.test/cover%20existing.png?caption=x');color:red;/*\\\r\n\f" };
		var html = new HtmlRenderer().Render(document, RendererTestData.CreateOptions()).Html;
		var parsed = new HtmlParser().ParseDocument(html);
		Assert.That(parsed.QuerySelector(".ln-cover").GetAttribute("style"),
			Is.EqualTo("background-image:url('https://example.test/cover%20existing.png?caption=x%27);color:red;/*%5C%0D%0A%0C')"));
	}

	[Test]
	public void CodeRemainsLiteral() {
		var options = RendererTestData.CreateOptions();
		var html = new HtmlRenderer().Render(RendererTestData.CreateDocument(), options).Html;
		var parsed = new HtmlParser().ParseDocument(html);
		Assert.That(parsed.QuerySelectorAll("pre code script"), Is.Empty, "Code must not become executable markup.");
		Assert.That(parsed.QuerySelector("pre code.language-html").TextContent, Does.Contain("<script>alert('literal')</script>"));
	}
}
