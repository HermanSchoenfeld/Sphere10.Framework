// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using AngleSharp.Html.Parser;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class SnippetRenderingTests {
	[Test]
	public void CalloutSnippetPreservesNestedContentAndEncodesText() {
		IRenderer<HtmlRenderResult> renderer = new HtmlRenderer();
		var callout = new Callout {
			Id = "notice",
			Icon = "💡",
			Content = [new Bold { Content = ["Keep <script>literal</script> & useful"] }],
			Children = [new ToDo { Content = ["Nested task"], Checked = true }]
		};

		var result = renderer.RenderSnippet(callout, new RenderOptions { Environment = RenderEnvironment.Online });
		var parsed = new HtmlParser().ParseDocument(result.Html);
		Assert.That(parsed.QuerySelector("#notice")?.TextContent, Does.Contain("Keep <script>literal</script> & useful").And.Contain("💡"));
		Assert.That(parsed.QuerySelector("#notice b")?.TextContent, Is.EqualTo("Keep <script>literal</script> & useful"));
		Assert.That(parsed.QuerySelector("#notice .ln-callout-children input[checked]"), Is.Not.Null);
		Assert.That(parsed.QuerySelector("#notice .ln-callout-children")?.TextContent, Does.Contain("Nested task"));
		Assert.That(parsed.QuerySelectorAll("script"), Is.Empty);
		Assert.That(result.Html, Does.Contain("&lt;script&gt;").And.Not.Contain("<html").And.Not.Contain("<head").And.Not.Contain("<body").And.Not.Contain("ln-page-header"));
		Assert.That(result.Assets, Is.Empty);
	}

	[Test]
	public void ToDoSnippetPreservesCheckedState([Values] bool isChecked) {
		var todo = new ToDo {
			Id = "task",
			Content = ["Review <draft> & publish"],
			Checked = isChecked
		};
		var result = new HtmlRenderer().RenderSnippet(todo, new RenderOptions { Environment = RenderEnvironment.Online });
		var parsed = new HtmlParser().ParseDocument(result.Html);
		var checkbox = parsed.QuerySelector("#task input[type=checkbox]");
		Assert.That(checkbox, Is.Not.Null);
		Assert.That(checkbox.HasAttribute("checked"), Is.EqualTo(isChecked));
		Assert.That(parsed.QuerySelector("#task")?.TextContent, Does.Contain("Review <draft> & publish"));
		Assert.That(parsed.QuerySelector("draft"), Is.Null);
		Assert.That(result.Html, Does.Not.Contain("<!DOCTYPE").IgnoreCase.And.Not.Contain("<html").And.Not.Contain("<head").And.Not.Contain("<body"));
	}

	[Test]
	public void OnlineSnippetUsesEmbeddedThemesWithoutDeployingFiles() {
		var themesDirectory = Path.Combine(Path.GetTempPath(), "localnotion-snippet-" + Guid.NewGuid().ToString("N"));
		var renderer = new HtmlRenderer(new ThemeCatalog(new ThemeOptions { ThemesDirectory = themesDirectory }));
		var result = renderer.RenderSnippet(
			new Callout { Content = ["No theme deployment needed"] },
			new RenderOptions { Environment = RenderEnvironment.Online, Themes = ["default"] }
		);

		Assert.That(result.Html, Does.Contain("No theme deployment needed").And.Not.Contain("render-assets").And.Not.Contain("theme://").And.Not.Contain("include://"));
		Assert.That(result.Assets, Is.Empty);
		Assert.That(Directory.Exists(themesDirectory), Is.False);
	}

	[Test]
	public void DocumentSnippetSuppressesPageFrameAndHeaderWithoutMutatingDocument() {
		var document = new Page {
			Title = "A full page title",
			Cover = "https://example.test/cover.jpg",
			Icon = "⭐",
			Frame = true,
			ShowTitle = true,
			Children = [new ToDo { Content = ["Only the child"] }]
		};
		var options = new RenderOptions { Environment = RenderEnvironment.Online };
		var renderer = new HtmlRenderer();
		var snippet = renderer.RenderSnippet(document, options).Html;
		var complete = renderer.Render(document, options).Html;

		Assert.That(snippet, Does.Contain("Only the child").And.Not.Contain(document.Title).And.Not.Contain(document.Cover).And.Not.Contain("<html"));
		Assert.That(document.Frame, Is.True);
		Assert.That(document.ShowTitle, Is.True);
		Assert.That(complete, Does.Contain(document.Title).And.Contain(document.Cover).And.Contain("<html"));
	}

	[Test]
	public void ReusedRendererStartsEachSnippetWithAnIndependentContext() {
		var renderer = new HtmlRenderer();
		var options = new RenderOptions { Environment = RenderEnvironment.Online };
		var first = new Toggle { Summary = new RichText { Content = ["First"] }, Open = true };
		var second = new ToDo { Content = ["Second"] };
		var firstHtml = renderer.RenderSnippet(first, options).Html;
		var secondHtml = renderer.RenderSnippet(second, options).Html;
		var repeatedHtml = renderer.RenderSnippet(first, options).Html;

		Assert.That(secondHtml, Does.Contain("Second").And.Not.Contain("First"));
		Assert.That(repeatedHtml, Is.EqualTo(firstHtml));
	}

	[Test]
	public void TextRendererCanRenderABlockThroughTheSameInterface() {
		IRenderer<string> renderer = new TextRenderer();
		var snippet = renderer.RenderSnippet(new Callout {
			Content = ["Standalone callout"],
			Children = [new ToDo { Content = ["Nested task"] }]
		});
		Assert.That(snippet, Is.EqualTo("Standalone callout" + Environment.NewLine + "Nested task" + Environment.NewLine + Environment.NewLine));
	}

	[Test]
	public void NullSnippetIsRejectedBeforeCreatingARenderingContext() {
		Assert.That(() => new HtmlRenderer().RenderSnippet(null), Throws.ArgumentNullException.With.Property("ParamName").EqualTo("node"));
	}
}
