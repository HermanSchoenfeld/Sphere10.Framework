// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Sphere10.Framework.Application;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// Writes pages that show the renderer's output for review in a browser: every layout of a database view, the authored sizes of
/// media, columns and tables, and a form in each of its modes. The pages are written with the files of their theme beside them, so
/// any static file server shows them. The fixture only runs when it is asked for by name. The environment variable
/// <c>VISUAL_RENDERER_DEMO_DIRECTORY</c> names the folder the pages go to, which otherwise is <c>render-demo</c> in the work directory
/// of the test run.
/// </summary>
[TestFixture]
[Explicit("Writes demonstration pages to disk for review in a browser.")]
public class DemonstrationPageTests {

	/// <summary>The folder of the theme files, beside each page.</summary>
	private const string AssetFolder = "assets";

	/// <summary>Writes the page of the database with a view of every layout.</summary>
	/// <param name="environment">The environment rendered for. An online page is written to a folder of its own, and draws the map.</param>
	[Test]
	public void WriteTheDatabasePage([Values] RenderEnvironment environment) {
		var document = new DocumentBlock {
			Metadata = new Metadata { SourceId = "database-demo", ObjectType = "page", Type = "page" },
			Title = "Database views",
			Name = "database-views",
			Description = "One database shown through a view of every layout.",
			Icon = new Icon { Emoji = "🗂️" },
			Children = [
				CreateParagraph(
					"One database of twenty-five projects, shown through a view of every layout. Each tab is a view. " +
					"The dashboard places other views of the same database."
				),
				DatabaseViewTestData.CreateDatabase(),
				CreateHeading(2, "A single view under a title"),
				DatabaseViewTestData.CreateDatabase() with {
					Metadata = new Metadata { SourceId = "single", Anchor = "single" },
					Views = DatabaseViewTestData.CreateDatabase().Views.Where(view => view.Key == "board").ToArray()
				},
				CreateHeading(2, "A database without views"),
				CreateParagraph("A database that has no views renders as the one sortable table it always has."),
				DatabaseViewTestData.CreateDatabase() with {
					Metadata = new Metadata { SourceId = "legacy", Anchor = "legacy" },
					Columns = DatabaseViewTestData.CreateDatabase().Columns.Take(4).ToArray(),
					Views = []
				}
			]
		};
		var path = Write(GetFolderName("database", environment), "index.html", document, environment);
		Assert.That(File.Exists(path), Is.True);
		TestContext.Out.WriteLine(path);
	}

	/// <summary>Writes the page of media, columns and tables with authored sizes, and three pages whose cover is positioned differently.</summary>
	/// <param name="environment">The environment rendered for. An online page is written to a folder of its own, and frames the embedded page.</param>
	[Test]
	public void WriteTheMediaPages([Values] RenderEnvironment environment) {
		// The covers are tall, so the position chooses which part of each shows.
		var folder = GetFolderName("media", environment);
		(string File, string Title, double? Position)[] covers = [
			("cover-top.html", "Cover at the top", 0),
			("cover-middle.html", "Cover at the middle", 0.5),
			("cover-bottom.html", "Cover at the bottom", 1),
			("cover-unset.html", "Cover without a position", null)
		];
		foreach (var cover in covers)
			Write(folder, cover.File, new DocumentBlock {
				Metadata = new Metadata { SourceId = cover.File, ObjectType = "page", Type = "page" },
				Title = cover.Title,
				Name = cover.File,
				CoverUrl = "https://picsum.photos/seed/cover/1200/1800",
				CoverPosition = cover.Position,
				TitleOnCover = true,
				Children = [
					CreateParagraph(
						"The cover is a tall photograph, positioned at " + (cover.Position?.ToString("0.#", CultureInfo.InvariantCulture) ?? "nothing") +
						" between its top (0) and its bottom (1)."
					),
					new ParagraphBlock { Text = [new TextInline { Text = "Back to the media page", Url = "index.html" }] }
				]
			}, environment);

		// The media page itself shows each size beside the same content without one.
		var path = Write(folder, "index.html", new DocumentBlock {
			Metadata = new Metadata { SourceId = "media-demo", ObjectType = "page", Type = "page" },
			Title = "Authored sizes",
			Name = "authored-sizes",
			Description = "Media, columns and tables that keep the sizes they were given.",
			Icon = new Icon { Emoji = "📐" },
			Children = [
				CreateHeading(1, "Covers"),
				new ListBlock {
					Items = covers.Select(cover => new ListItemBlock { Text = [new TextInline { Text = cover.Title, Url = cover.File }] }).ToArray()
				},
				CreateHeading(1, "Images"),
				CreateImage("No size: the image is as the theme shows every image.", 11),
				CreateImage("Width 320.", 12) with { Width = 320 },
				CreateImage("Width 320, aligned left.", 13) with { Width = 320, Alignment = MediaAlignment.Left },
				CreateImage("Width 320, aligned centre.", 14) with { Width = 320, Alignment = MediaAlignment.Center },
				CreateImage("Width 320, aligned right.", 15) with { Width = 320, Alignment = MediaAlignment.Right },
				CreateImage("Width 480 and height 160: the picture fills the authored box.", 16) with { Width = 480, Height = 160 },
				CreateImage("Width 400 with a height of half the width.", 17) with { Width = 400, AspectRatio = 0.5 },
				CreateImage("Height 140 only.", 18) with { Height = 140 },
				CreateImage("Proportions only: a third as high as wide.", 19) with { AspectRatio = 1d / 3 },
				CreateImage("Page width.", 20) with { Span = MediaSpan.PageWidth, Height = 220 },
				CreateImage("Full width of the window, 200 high.", 21) with { Span = MediaSpan.FullWidth, Height = 200 },
				CreateHeading(1, "Frames"),
				new MediaBlock {
					Type = MediaType.Video,
					Url = "https://example.test/video.mp4",
					Caption = CreateText("A video without a size keeps the proportions of the theme.")
				},
				new MediaBlock {
					Type = MediaType.Video,
					Url = "https://example.test/video.mp4",
					Width = 480,
					Height = 360,
					Alignment = MediaAlignment.Center,
					Caption = CreateText("A video 480 wide and 360 high, centred.")
				},
				new MediaBlock { Type = MediaType.Pdf, Url = "https://example.test/document.pdf", Height = 240, Caption = CreateText("A document 240 high.") },
				new MediaBlock {
					Type = MediaType.Embed,
					Url = "https://example.org/",
					Height = 320,
					Caption = CreateText("An embedded page 320 high. A page that works without the web shows its link instead.")
				},
				new MediaBlock {
					Type = MediaType.Embed,
					Url = "https://example.org/",
					Width = 400,
					AspectRatio = 1,
					Alignment = MediaAlignment.Right,
					Caption = CreateText("An embedded page 400 wide and as high, aligned right.")
				},
				CreateHeading(1, "Columns"),
				CreateParagraph("Ratios 1 : 2 : 1."),
				CreateColumns(1, 2, 1),
				CreateParagraph("Ratios 3 : 1."),
				CreateColumns(3, 1),
				CreateParagraph("No ratios: the columns are equal, as before."),
				CreateColumns(null, null, null),
				CreateHeading(1, "Tables"),
				CreateParagraph("Column widths 80, 240 and 400."),
				CreateTable([80, 240, 400]),
				CreateParagraph("The first column 160 wide and the others automatic."),
				CreateTable([160, null, null]),
				CreateParagraph("Wider than the page: the table scrolls instead of squeezing its columns."),
				CreateTable([300, 500, 700, 400]),
				CreateParagraph("No widths: the table is as before."),
				CreateTable([]),
				CreateHeading(1, "Blocks"),
				CreateHeading(2, "A heading of the second level"),
				CreateHeading(3, "A heading of the third level"),
				CreateHeading(4, "A heading of the fourth level"),
				new HeadingBlock {
					Level = 4,
					Text = CreateText("A heading of the fourth level that opens"),
					IsToggleable = true,
					Children = [CreateParagraph("The content under the heading.")]
				},
				new GroupBlock { Children = [
					CreateParagraph("A paragraph inside a group, which has no markup of its own."),
					CreateParagraph("A second paragraph of the same group.")
				] },
				new BookmarkBlock {
					Url = "https://example.org/",
					Title = "A link preview",
					Description = "A link preview is a bookmark: its title, description, image and address.",
					ImageUrl = DatabaseViewTestData.CreateImageUrl(30)
				},
				CreateParagraph("Below this paragraph is a block of a kind the renderer does not know. A reader sees its fallback text only."),
				new UnsupportedBlock {
					Type = "seating_chart",
					FallbackText = "A seating chart that cannot be shown here.",
					Diagnostic = "{\"type\":\"seating_chart\",\"seats\":12}"
				},
				CreateParagraph("And one without fallback text, which shows nothing."),
				new UnsupportedBlock { Type = "hologram", Diagnostic = "{\"type\":\"hologram\"}" }
			]
		}, environment);
		Assert.That(File.Exists(path), Is.True);
		TestContext.Out.WriteLine(path);
	}

	/// <summary>
	/// Writes the gallery form three ways: empty to fill in, sent back with the server's messages, and drawn as the answers of a submission.
	/// The forms post to <c>/api/forms/v1/gallery/submissions</c> of the server that shows them.
	/// </summary>
	/// <param name="environment">The environment rendered for.</param>
	[Test]
	public async Task WriteTheFormPages([Values] RenderEnvironment environment) {
		var folder = GetFolderName("forms", environment);
		var options = new FormVisualOptions { Action = "/api/forms/v1/gallery/submissions", FileUrl = "/api/forms/v1/gallery/files/{Value}" };
		var values = FormTestData.CreateGalleryValues();
		values["Brief"] = "1d1c2b8e-6b7a-4c41-9d0e-2a2f0b8f5c11";
		var pages = new (string File, string Title, FormBindContext Context, FormVisualOptions Options)[] {
			("index.html", "A form to fill in", null, options),
			(
				"errors.html",
				"A form sent back with the server's messages",
				new FormBindContext { Values = new FormValues { ["FirstName"] = "A", ["Email"] = "not-an-address", ["Question"] = "Too short" }, Mode = FormMode.Edit },
				options with {
					Errors = [
						new FormFieldMessage("FirstName", "First name must be between 2 and 80 characters"),
						new FormFieldMessage("Email", "Enter a valid email address"),
						new FormFieldMessage("Question", "Your question must be between 20 and 2000 characters"),
						new FormFieldMessage(null, "Some answers need your attention before the form can be sent.")
					]
				}
			),
			(
				"answers.html",
				"The answers of a submission",
				new FormBindContext { Values = values, Mode = FormMode.View },
				options with { Files = [new FormSubmissionFile { Field = "Brief", Key = Guid.Parse(values["Brief"]), FileName = "project-brief.pdf" }] }
			)
		};
		foreach (var page in pages) {
			var form = await FormTestData.BuildAsync(FormTestData.GalleryJson, page.Context, page.Options);
			var path = Write(folder, page.File, new DocumentBlock {
				Metadata = new Metadata { SourceId = page.File, ObjectType = "page", Type = "page" },
				Title = page.Title,
				Name = Path.GetFileNameWithoutExtension(page.File),
				Icon = new Icon { Emoji = "📝" },
				Children = [CreateParagraph("The gallery form holds every kind of control a form can have."), form]
			}, environment);
			Assert.That(File.Exists(path), Is.True);
			TestContext.Out.WriteLine(path);
		}
	}

	/// <summary>Returns the name of the folder that a page is written to, which says when the page is the online one.</summary>
	/// <param name="name">The name of the page.</param>
	/// <param name="environment">The environment rendered for.</param>
	private static string GetFolderName(string name, RenderEnvironment environment)
		=> environment == RenderEnvironment.Online ? name + "-online" : name;

	/// <summary>Renders a document with the default theme and writes it with the files of the theme beside it. Returns the path of the page.</summary>
	/// <param name="folder">The name of the folder, inside the folder of the demonstration pages.</param>
	/// <param name="file">The name of the page's file.</param>
	/// <param name="document">The document.</param>
	/// <param name="environment">The environment rendered for.</param>
	private static string Write(string folder, string file, DocumentBlock document, RenderEnvironment environment) {
		// The page addresses the files of its theme relative to itself, so it works from any folder of any server.
		var root = Environment.GetEnvironmentVariable("VISUAL_RENDERER_DEMO_DIRECTORY").ToNullWhenWhitespace() ?? Path.Combine(
			TestContext.CurrentContext.WorkDirectory,
			"render-demo"
		);
		var directory = Path.Combine(root, folder);
		var result = new HtmlRenderer().Render(
			document,
			new RenderOptions { Themes = ["default"], Environment = environment, AssetBaseUrl = AssetFolder, ThemeHosting = ThemeHosting.Local }
		);
		foreach (var asset in result.Assets) {
			var path = Path.Combine(directory, AssetFolder, asset.RelativePath.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllBytes(path, asset.Content.ToArray());
		}
		Directory.CreateDirectory(directory);
		File.WriteAllText(Path.Combine(directory, file), result.Html);
		return Path.Combine(directory, file);
	}

	/// <summary>Creates a run of plain text.</summary>
	/// <param name="text">The text.</param>
	private static VisualInline[] CreateText(string text)
		=> [new TextInline { Text = text }];

	/// <summary>Creates a paragraph of plain text.</summary>
	/// <param name="text">The text.</param>
	private static ParagraphBlock CreateParagraph(string text)
		=> new() { Text = CreateText(text) };

	/// <summary>Creates a heading of plain text.</summary>
	/// <param name="level">The level of the heading.</param>
	/// <param name="text">The text.</param>
	private static HeadingBlock CreateHeading(int level, string text)
		=> new() { Level = level, Text = CreateText(text) };

	/// <summary>Creates an image with a caption that says how it is sized.</summary>
	/// <param name="caption">The caption.</param>
	/// <param name="seed">The number of the photograph.</param>
	private static MediaBlock CreateImage(string caption, int seed)
		=> new() { Type = MediaType.Image, Url = DatabaseViewTestData.CreateImageUrl(seed), Caption = CreateText(caption) };

	/// <summary>Creates columns with the given ratios, each holding a callout that names its ratio.</summary>
	/// <param name="widths">The ratio of each column, or null for a column without one.</param>
	private static ColumnListBlock CreateColumns(params double?[] widths)
		=> new() {
			Columns = widths.Select(width => new ColumnBlock {
				Width = width,
				Children = [new CalloutBlock {
					Text = CreateText(width == null ? "No ratio" : $"Ratio {width}"),
					Icon = new Icon { Emoji = "↔️" },
					Color = Color.BlueBackground
				}]
			}).ToArray()
		};

	/// <summary>Creates a table of three rows whose columns have the given widths, and whose cells name them.</summary>
	/// <param name="widths">The width of each column, or null for an automatic one. No widths at all makes a table of three automatic columns.</param>
	private static TableBlock CreateTable(int?[] widths) {
		var count = widths.Length == 0 ? 3 : widths.Length;
		return new TableBlock {
			ColumnCount = count,
			FirstRowIsHeader = true,
			ColumnWidths = widths,
			Rows = Enumerable.Range(0, 3).Select(row => new TableRowBlock {
				Cells = Enumerable.Range(0, count).Select(column => new TableCellBlock {
					Text = CreateText(row == 0
						? widths.Length == 0 || widths[column] == null ? "Automatic" : $"{widths[column]} wide"
						: "A cell with enough text to show how the column wraps it.")
				}).ToArray()
			}).ToArray()
		};
	}
}
