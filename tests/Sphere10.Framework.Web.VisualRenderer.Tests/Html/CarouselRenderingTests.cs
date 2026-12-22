// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class CarouselRenderingTests {
	private const string Markup =
		"<Carousel id=\"banner\">" +
		"<Slide id=\"first\" title=\"AI\" background=\"https://example.invalid/ai.webp\"><Heading level=\"1\">Full-Stack AI</Heading><Paragraph>From strategy to operations</Paragraph></Slide>" +
		"<Slide id=\"second\" title=\"Software\"><Heading level=\"1\">Software</Heading></Slide>" +
		"</Carousel>";

	[Test]
	public void MarkupReadsEachSlideWithItsBlocks() {
		var result = VisualMarkup.Read(Markup);

		Assert.That(result.Problems, Is.Empty);
		var carousel = (Carousel)((Page)result.Root).Children.Single();
		Assert.That(carousel.Slides.Select(slide => slide.Title), Is.EqualTo(new[] { "AI", "Software" }));
		Assert.That(carousel.Slides[0].Background, Is.EqualTo("https://example.invalid/ai.webp"));
		Assert.That(carousel.Slides[1].Background, Is.Null);
		Assert.That(carousel.Slides[0].Children.Select(block => block.GetType()), Is.EqualTo(new[] { typeof(Heading), typeof(Paragraph) }));
	}

	[Test]
	public void MarkupIsWrittenAsItIsRead() {
		var written = VisualMarkup.WriteContent(((Page)VisualMarkup.Read(Markup).Root).Children);
		Assert.That(written, Does.Contain("<Slide id=\"first\" title=\"AI\" background=\"https://example.invalid/ai.webp\">"));
		Assert.That(VisualMarkup.WriteContent(((Page)VisualMarkup.Read(written).Root).Children), Is.EqualTo(written));
	}

	[Test]
	public void ASlideStandsOnlyInACarousel() {
		Assert.That(VisualMarkup.Read("<Slide title=\"Alone\"><Paragraph>x</Paragraph></Slide>").Problems, Is.Not.Empty);
	}

	[Test]
	public void SafeMarkupTakesOnlyAWebPictureAsABackground() {
		Assert.That(VisualMarkup.Read(Markup, VisualMarkupOptions.Safe).Problems, Is.Empty);
		var refused = VisualMarkup.Read("<Carousel><Slide background=\"javascript:alert(1)\" /></Carousel>", VisualMarkupOptions.Safe);
		Assert.That(refused.Problems.Select(problem => problem.Message), Has.Some.Contains("background"));
	}

	/// <summary>The default themes draw a carousel whose first slide shows, each slide's picture behind its blocks.</summary>
	[Test]
	public void DefaultThemesDrawTheSlidesWithTheirPictures() {
		var html = new HtmlParser().ParseDocument(new HtmlRenderer().RenderSnippet(Read()).Html);

		var carousel = html.QuerySelector("#banner.carousel");
		Assert.That(carousel, Is.Not.Null);
		Assert.That(carousel.GetAttribute("data-ln-slides"), Is.EqualTo("2"));
		var slides = carousel.QuerySelectorAll(".carousel-item");
		Assert.That(slides.Select(slide => slide.Id), Is.EqualTo(new[] { "first", "second" }));
		Assert.That(slides[0].ClassList, Does.Contain("active"));
		Assert.That(slides[1].ClassList, Does.Not.Contain("active"));
		Assert.That(slides[0].QuerySelector("img.ln-slide-background").GetAttribute("src"), Is.EqualTo("https://example.invalid/ai.webp"));
		Assert.That(slides[1].QuerySelector("img"), Is.Null);
		Assert.That(slides[0].QuerySelector("h1").TextContent, Is.EqualTo("Full-Stack AI"));
		Assert.That(carousel.QuerySelectorAll("[data-bs-slide]"), Has.Length.EqualTo(2));
	}

	[Test]
	public void APictureAddressIsEncoded() {
		var carousel = new Carousel { Slides = [new Slide { Background = "https://example.invalid/a.webp?x=\"1\"&y=<2>" }] };
		var html = new HtmlParser().ParseDocument(new HtmlRenderer().RenderSnippet(carousel).Html);
		Assert.That(html.QuerySelector("img.ln-slide-background").GetAttribute("src"), Is.EqualTo("https://example.invalid/a.webp?x=\"1\"&y=<2>"));
		Assert.That(html.QuerySelectorAll("img"), Has.Length.EqualTo(1));
	}

	[Test]
	public void EditingWrapsTheCarouselAndItsSlides() {
		var html = new HtmlParser().ParseDocument(new HtmlRenderer().RenderSnippet(Read(), new RenderOptions { Mode = RenderMode.Editable }).Html);
		Assert.That(html.QuerySelector("#editor-banner #banner.carousel"), Is.Not.Null);
		Assert.That(html.QuerySelectorAll("[id^='editor-'] > .carousel-item, [id^='editor-'] .carousel-item"), Has.Length.EqualTo(2));
	}

	[Test]
	public void TextWritesTheSlidesBlocksAndNotTheirTitles() {
		var text = new TextRenderer().RenderSnippet(Read());
		Assert.That(text, Does.Contain("Full-Stack AI").And.Contain("From strategy to operations").And.Contain("Software"));
		Assert.That(text, Does.Not.Contain("AI" + Environment.NewLine + "Full-Stack"));
	}

	private static Carousel Read() => (Carousel)((Page)VisualMarkup.Read(Markup).Root).Children.Single();
}
