// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class TypedTextRenderingTests {
	private const string Markup = "<TypedText level=\"3\" id=\"motto\"><Phrase>Experts in <Bold>Technology</Bold></Phrase><Phrase>Delivery</Phrase></TypedText>";

	[Test]
	public void MarkupReadsEachPhraseWithItsStyles() {
		var result = VisualMarkup.Read(Markup);

		Assert.That(result.Problems, Is.Empty);
		var typed = (TypedText)((Page)result.Root).Children.Single();
		Assert.That(typed.Level, Is.EqualTo(3));
		Assert.That(typed.Phrases, Has.Length.EqualTo(2));
		Assert.That(typed.Phrases[0].Content[0], Is.EqualTo("Experts in "));
		Assert.That(((Bold)typed.Phrases[0].Content[1]).Content, Is.EqualTo(new object[] { "Technology" }));
		Assert.That(typed.Phrases[1].Content, Is.EqualTo(new object[] { "Delivery" }));
	}

	[Test]
	public void MarkupIsWrittenAsItIsRead() {
		var page = (Page)VisualMarkup.Read(Markup).Root;
		var written = VisualMarkup.WriteContent(page.Children);
		Assert.That(written, Does.Contain("<Phrase>Experts in <Bold>Technology</Bold></Phrase>"));
		Assert.That(VisualMarkup.WriteContent(((Page)VisualMarkup.Read(written).Root).Children), Is.EqualTo(written));
	}

	[Test]
	public void APhraseStandsOnlyInTypedText() {
		Assert.That(VisualMarkup.Read("<Phrase>Alone</Phrase>").Problems, Is.Not.Empty);
	}

	/// <summary>The default themes draw each phrase as a paragraph for the script that types them, and show the first until it does.</summary>
	[Test]
	public void DefaultThemesDrawThePhrasesApartAndShowTheFirst() {
		var html = Parse(new HtmlRenderer().RenderSnippet(Read()).Html);

		var phrases = html.QuerySelectorAll("#typed-strings-motto > p").Select(phrase => phrase.InnerHtml).ToArray();
		Assert.That(phrases, Is.EqualTo(new[] { "Experts in <b>Technology</b>", "Delivery" }));
		var heading = html.QuerySelector("h3#motto");
		Assert.That(heading, Is.Not.Null);
		Assert.That(heading.QuerySelector("span[data-typed]").InnerHtml, Is.EqualTo("Experts in <b>Technology</b>"));
	}

	/// <summary>
	/// Under a typed theme, typed text is drawn exactly as a heading whose phrases its author joined with | was drawn before, so a website keeps its
	/// pages as they were.
	/// </summary>
	[Test]
	public void TypedThemesDrawTypedTextAsTheyDrewAJoinedHeading([Values(1, 2, 3)] int level) {
		var themes = WriteHeadingIncludes();
		var catalog = new ThemeCatalog(new ThemeOptions { ThemesDirectory = themes });
		var options = new RenderOptions { Themes = ["default", "typed_test", $"h{level}_typed"] };
		var typed = Read() with { Level = level };
		var heading = new Heading { Id = "motto", Level = level, Content = ["Experts in ", new Bold { Content = ["Technology"] }, "|Delivery"] };

		var typedHtml = new HtmlRenderer(catalog).RenderSnippet(typed, options).Html;
		var headingHtml = new HtmlRenderer(catalog).RenderSnippet(heading, options).Html;

		Assert.That(typedHtml, Is.EqualTo(headingHtml));
		Assert.That(Parse(typedHtml).QuerySelector("#typed-strings-motto > p").InnerHtml, Is.EqualTo("Experts in <b>Technology</b>|Delivery"));
	}

	[Test]
	public void APhraseWithoutTextIsLeftOut() {
		var typed = Read() with { Phrases = [new Phrase(), .. Read().Phrases, new Phrase { Content = [] }] };
		var html = Parse(new HtmlRenderer().RenderSnippet(typed).Html);
		Assert.That(html.QuerySelectorAll("#typed-strings-motto > p"), Has.Length.EqualTo(2));
	}

	[Test]
	public void ALevelOutsideOneToFourIsRefused() {
		Assert.That(() => new HtmlRenderer().RenderSnippet(Read() with { Level = 5 }), Throws.InstanceOf<ArgumentOutOfRangeException>());
	}

	[Test]
	public void EditingWrapsTypedTextLikeEveryBlock() {
		var html = Parse(new HtmlRenderer().RenderSnippet(Read(), new RenderOptions { Mode = RenderMode.Editable }).Html);
		Assert.That(html.QuerySelector("#editor-motto h3#motto"), Is.Not.Null);
	}

	[Test]
	public void TextWritesEachPhraseOnItsOwnLine() {
		var text = new TextRenderer().RenderSnippet(Read());
		Assert.That(text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries), Is.EqualTo(new[] { "Experts in Technology", "Delivery" }));
	}

	private static TypedText Read() => (TypedText)((Page)VisualMarkup.Read(Markup).Root).Children.Single();

	private static AngleSharp.Html.Dom.IHtmlDocument Parse(string html) => new HtmlParser().ParseDocument(html);

	// The typed themes take their classes from includes that a website's themes define, which a theme of the test stands in for.
	private static string WriteHeadingIncludes() {
		var folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "typed-themes-" + Guid.NewGuid().ToString("N"), "typed_test");
		Directory.CreateDirectory(folder);
		System.IO.File.WriteAllText(Path.Combine(folder, ".config.json"), "{\"type\":\"html\"}");
		foreach (var level in new[] { 1, 2, 3 })
			foreach (var include in new[] { "fontsize", "align", "color", "shadow" })
				System.IO.File.WriteAllText(Path.Combine(folder, $"h{level}_{include}.inc"), include == "fontsize" ? "fs-" + (level + 1) : string.Empty);
		return Path.GetDirectoryName(folder);
	}
}
