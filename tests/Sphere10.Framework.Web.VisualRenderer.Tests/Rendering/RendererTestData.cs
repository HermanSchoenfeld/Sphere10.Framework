// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

internal static class RendererTestData {
	public static RenderOptions CreateOptions() => new() { AssetBaseUrl = "/render-assets" };

	public static Page CreateDocument() => new() {
		Id = "explicit-anchor",
		SourceId = "source-object",
		ObjectType = "page",
		SourceType = "page",
		Title = "Standalone <renderer>",
		Name = "manual-page",
		Description = "An independent renderer fixture",
		Author = "Another application",
		Keywords = ["render", "independent"],
		Cover = "https://example.test/cover.png",
		Icon = "⭐",
		TitleOnCover = true,
		Created = new DateTimeOffset(2026, 1, 2, 3, 4, 0, TimeSpan.Zero),
		Subtitle = new RichText { Content = ["A subtitle"] },
		Children = [
			new Heading {
				Level = 2, Toggleable = true, Content = [new Link { Url = "https://example.test/page#destination", Content = ["Heading link"] }],
				Children = [new Paragraph { Content = ["Inside the heading"] }]
			},
			new Paragraph {
				Content = [
					new Bold { Content = [new Italic { Content = [new Strikethrough { Content = [new Underline { Content = [new Highlight { Color = Color.BlueBackground, Content = ["Literal {title} & <markup>"] }] }] }] }] },
					new Link { Url = "https://example.test/resolved", PlainText = "https://example.test/original", Content = ["Link label"] },
					new Equation { Expression = "x^{2}" },
					new Person { Name = "Example user", Email = "person@example.test" },
					new Date { Start = new DateTimeOffset(2026, 1, 2, 0, 0, 0, TimeSpan.Zero), Time = false },
					new Reference { Label = "A reference", Url = "https://example.test/page#destination", Icon = "📄", Indicator = true }
				]
			},
			new NumberedList { Start = 4, Items = [
				new ListItem { Content = ["Numbered"], Children = [
					new BulletedList { Items = [new ListItem { Content = ["Nested bullet"] }] }
				] },
				new ListItem { Content = ["Next numbered"] }
			] },
			new Columns { Children = [
				new Column { Children = [new Quote { Content = ["Quoted"] }] },
				new Column { Children = [new Callout { Content = ["Callout"], Icon = "https://example.test/icon.png" }] }
			] },
			new Table { ColumnCount = 2, Header = TableHeader.Both, Rows = [
				new TableRow { Cells = [new TableCell { Content = ["Header A"] }, new TableCell { Content = ["Header B"] }] },
				new TableRow { Cells = [new TableCell { Content = ["Row header"] }, new TableCell { Content = ["Data cell"] }] }
			] },
			new Database {
				Properties = [new Property { Label = "Title" }, new Property { Label = "Checked" }, new Property { Label = "Computed" }, new Property { Label = "Unknown" }, new Property { Label = "Missing" }],
				Records = [new Record { Values = [
					new ReferenceValue { Block = true, References = [new Reference { Label = "Row page", Url = "https://example.test/row" }] },
					new BooleanValue { Value = true },
					new ComputedValue { Value = new CompoundValue { Values = [new NumberValue { Number = 42 }, new TextValue { Content = ["Nested value"] }] } },
					new UnsupportedValue { Diagnostic = "Unknown property diagnostic" }
				] }]
			},
			new ToDo { Content = ["Done"], Checked = true },
			new Toggle { Summary = new RichText { Content = ["Toggle"] }, Open = true, Children = [new Divider()] },
			new CodeBlock { Code = "<script>alert('literal')</script>\n{title}", Language = CodeLanguage.Html },
			new EquationBlock { Expression = "a_{1} + b_{2}" },
			new Image { Url = "https://example.test/image.png", Alt = "An image" },
			new Audio { Url = "https://example.test/audio.mp3" },
			new Video { Provider = EmbedProvider.YouTube, ProviderId = "video-123", Url = "https://example.test/video", Caption = new RichText { Content = ["Video caption"] } },
			new Pdf { Url = "https://example.test/document.pdf" },
			new File { Url = "https://example.test/file.bin", FileName = "file.bin" },
			new Embed { Provider = EmbedProvider.Twitter, Url = "https://twitter.com/example/status/1" },
			new ReferenceBlock { Label = "Missing reference", Available = false },
			new ReferenceBlock { Label = "Self reference", Url = "" },
			new Breadcrumb { Items = [new BreadcrumbItem { Label = "Home", Url = "https://example.test" }, new BreadcrumbItem { Current = true, Label = "Current" }] },
			new TableOfContents { Entries = [new TableOfContentsEntry { Label = "Contents entry", Url = "#explicit-anchor" }] },
			new Unsupported { Kind = "unknown", FallbackText = "Unknown visual", Diagnostic = "{\"type\":\"unknown\"}" },
			new Html { Markup = "<b id=\"trusted-content\">Trusted</b>", PlainText = "code text fallback" + Environment.NewLine },
			new Paragraph { Content = ["Ignored HTML-only content"], PlainText = "" }
		]
	};
}
