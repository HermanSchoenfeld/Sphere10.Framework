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
/// Verifies that media, covers, columns and tables keep the sizes and positions they were given, that the modifiers of a theme still
/// overrule them, and that content without them renders as it did before those members existed.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class AuthoredSizeRenderingTests {

	#region Images

	/// <summary>Checks that an image without an authored size or position renders as the template wrote it before those members existed.</summary>
	[Test]
	public void AnImageWithoutASizeRendersAsBefore() {
		var figure = RenderMedia(new Image { Url = "https://example.test/image.png" }).QuerySelector("figure");
		Assert.That(figure.Attributes.Select(attribute => attribute.Name), Is.EqualTo(new[] { "id" }));
		Assert.That(figure.QuerySelector("img").Attributes.Select(attribute => attribute.Name), Is.EqualTo(new[] { "class", "src", "alt" }));
		Assert.That(figure.QuerySelector("img").ClassName, Is.EqualTo("img-fluid d-block mx-auto"));
	}

	/// <summary>Checks the attributes that give an image its authored width, height and proportions.</summary>
	/// <param name="width">The authored width, or null.</param>
	/// <param name="height">The authored height, or null.</param>
	/// <param name="ratio">The authored proportion of height to width, or null.</param>
	/// <param name="expectedWidth">The expected width attribute, or null for none.</param>
	/// <param name="expectedHeight">The expected height attribute, or null for none.</param>
	/// <param name="expectedStyle">The expected style, or null for none.</param>
	[TestCase(320, null, null, "320", null, null, TestName = "AnImageWithAWidthHasThatWidth")]
	[TestCase(480, 160, null, "480", "160", "aspect-ratio:480 / 160;object-fit:cover", TestName = "AnImageWithAWidthAndAHeightKeepsItsAuthoredBox")]
	[TestCase(400, null, 0.5, "400", "200", "aspect-ratio:400 / 200;object-fit:cover", TestName = "AnImageWithAWidthAndProportionsHasTheHeightTheyGive")]
	[TestCase(null, 140, null, null, null, "height:140px;width:auto;object-fit:contain", TestName = "AnImageWithAHeightOnlyHasThatHeight")]
	[TestCase(null, 150, 0.5, "300", "150", "aspect-ratio:300 / 150;object-fit:cover", TestName = "AnImageWithAHeightAndProportionsHasTheWidthTheyGive")]
	[TestCase(null, null, 0.25, null, null, "aspect-ratio:1 / 0.25;object-fit:cover", TestName = "AnImageWithProportionsOnlyHasThoseProportions")]
	[TestCase(0, -5, 0d, null, null, null, TestName = "AnImageWithSizesThatAreNotPositiveHasNoSize")]
	public void AnImageHasItsAuthoredSize(int? width, int? height, double? ratio, string expectedWidth, string expectedHeight, string expectedStyle) {
		// A size that is not set is zero.
		var image = RenderMedia(new Image {
			Url = "https://example.test/image.png",
			Width = width ?? 0,
			Height = height ?? 0,
			AspectRatio = ratio ?? 0
		}).QuerySelector("figure > img");
		Assert.That(image.GetAttribute("width"), Is.EqualTo(expectedWidth));
		Assert.That(image.GetAttribute("height"), Is.EqualTo(expectedHeight));
		Assert.That(image.GetAttribute("style"), Is.EqualTo(expectedStyle));

		// The class that scales an image down on a narrow screen stays.
		Assert.That(image.ClassList, Does.Contain("img-fluid"));
	}

	/// <summary>Checks that the figure of a media says how it is aligned and how far it spans, and that one without either says nothing.</summary>
	/// <param name="alignment">The authored alignment.</param>
	/// <param name="span">The authored span.</param>
	/// <param name="expected">The expected classes of the figure, or null for none.</param>
	[TestCase(MediaAlignment.Default, MediaSpan.Natural, null)]
	[TestCase(MediaAlignment.Left, MediaSpan.Natural, "ln-media ln-media-left")]
	[TestCase(MediaAlignment.Center, MediaSpan.Natural, "ln-media ln-media-center")]
	[TestCase(MediaAlignment.Right, MediaSpan.Natural, "ln-media ln-media-right")]
	[TestCase(MediaAlignment.Default, MediaSpan.PageWidth, "ln-media ln-media-page-width")]
	[TestCase(MediaAlignment.Right, MediaSpan.FullWidth, "ln-media ln-media-right ln-media-full-width")]
	public void AMediaHasItsAuthoredAlignmentAndSpan(MediaAlignment alignment, MediaSpan span, string expected) {
		foreach (var type in new[] { MediaType.Image, MediaType.Video, MediaType.Pdf }) {
			var figure = RenderMedia(CreateMedia(type) with { Url = "https://example.test/media", Align = alignment, Span = span }).QuerySelector("figure");
			Assert.That(figure.GetAttribute("class"), Is.EqualTo(expected), type.ToString());
			Assert.That(figure.HasAttribute("style"), Is.False);
		}
	}

	/// <summary>Checks that an image that spans the page keeps an authored height and gives up its authored width.</summary>
	[Test]
	public void AnImageThatSpansThePageKeepsItsHeight() {
		var image = RenderMedia(new Image {
			Url = "https://example.test/image.png",
			Height = 220,
			Span = MediaSpan.PageWidth
		}).QuerySelector("img");
		Assert.That(image.GetAttribute("style"), Is.EqualTo("height:220px;object-fit:cover"));
		Assert.That(image.HasAttribute("width"), Is.False);
	}

	/// <summary>Checks that a theme which sets the width, height or alignment of its images overrules the authored one, and leaves the others.</summary>
	/// <param name="theme">The modifier theme.</param>
	/// <param name="keepsWidth">Whether the authored width still applies.</param>
	/// <param name="keepsHeight">Whether the authored height still applies.</param>
	/// <param name="keepsAlignment">Whether the authored alignment still applies.</param>
	[TestCase("image_width_50pc", false, true, true)]
	[TestCase("image_height_md", true, false, true)]
	[TestCase("image_align_left", true, true, false)]
	public void AThemeModifierOverrulesTheAuthoredSizeOfAnImage(string theme, bool keepsWidth, bool keepsHeight, bool keepsAlignment) {
		var media = new Image { Url = "https://example.test/image.png", Width = 320, Height = 200, Align = MediaAlignment.Right };
		var figure = RenderMedia(media, themes: ["default", theme]).QuerySelector("figure");
		var image = figure.QuerySelector("img");
		Assert.That(image.HasAttribute("width"), Is.EqualTo(keepsWidth));
		Assert.That(image.HasAttribute("height") || (image.GetAttribute("style") ?? string.Empty).Contains("height:200px"), Is.EqualTo(keepsHeight));
		Assert.That(figure.ClassList.Contains("ln-media-right"), Is.EqualTo(keepsAlignment));
	}

	#endregion

	#region Frames

	/// <summary>Checks that a video, a document and an embedded page without a size keep the proportions of the theme, as before.</summary>
	/// <param name="type">The type of the media.</param>
	/// <param name="provider">The provider of an embedded video, or none.</param>
	[TestCase(MediaType.Video, EmbedProvider.None)]
	[TestCase(MediaType.Pdf, EmbedProvider.None)]
	[TestCase(MediaType.Embed, EmbedProvider.None)]
	[TestCase(MediaType.Video, EmbedProvider.YouTube)]
	[TestCase(MediaType.Video, EmbedProvider.Vimeo)]
	[TestCase(MediaType.Video, EmbedProvider.Rumble)]
	[TestCase(MediaType.Video, EmbedProvider.BitChute)]
	public void AFrameWithoutASizeKeepsTheProportionsOfTheTheme(MediaType type, EmbedProvider provider) {
		var figure = RenderMedia(
			CreateMedia(type) with { Provider = provider, ProviderId = "id", Url = "https://example.test/media" },
			RenderEnvironment.Online
		).QuerySelector("figure");
		Assert.That(figure.Attributes.Select(attribute => attribute.Name), Is.EqualTo(new[] { "id" }));
		Assert.That(figure.QuerySelector(".ratio").Attributes.Select(attribute => attribute.Name), Is.EqualTo(new[] { "class" }));
		Assert.That(figure.QuerySelector(".ratio").ClassName, Is.EqualTo("ratio ratio-16x9"));
	}

	/// <summary>Checks that the frame of a video, a document or an embedded page has its authored height or proportions in place of the theme's.</summary>
	/// <param name="width">The authored width, or null.</param>
	/// <param name="height">The authored height, or null.</param>
	/// <param name="ratio">The authored proportion of height to width, or null.</param>
	/// <param name="expectedFigure">The expected style of the figure, or null for none.</param>
	/// <param name="expectedFrame">The expected style of the frame's box.</param>
	[TestCase(480, 360, null, "max-width:480px", "--bs-aspect-ratio:75%", TestName = "AFrameWithAWidthAndAHeightKeepsItsBoxAndScalesDown")]
	[TestCase(null, 500, null, null, "--bs-aspect-ratio:500px", TestName = "AFrameWithAHeightOnlyHasThatHeight")]
	[TestCase(null, null, 1.0, null, "--bs-aspect-ratio:100%", TestName = "AFrameWithProportionsOnlyHasThoseProportions")]
	[TestCase(400, null, 0.5, "max-width:400px", "--bs-aspect-ratio:50%", TestName = "AFrameWithAWidthAndProportionsHasBoth")]
	public void AFrameHasItsAuthoredSize(int? width, int? height, double? ratio, string expectedFigure, string expectedFrame) {
		// Every kind of frame takes its size the same way.
		Media[] frames = [
			new Video { Url = "https://example.test/video.mp4" },
			new Pdf { Url = "https://example.test/document.pdf" },
			new Embed { Url = "https://example.test/page" },
			new Video { Provider = EmbedProvider.YouTube, ProviderId = "id" },
			new Video { Provider = EmbedProvider.Vimeo, ProviderId = "id" },
			new Video { Provider = EmbedProvider.Rumble, ProviderId = "id" },
			new Video { Provider = EmbedProvider.BitChute, ProviderId = "id" }
		];
		foreach (var frame in frames) {
			// A size that is not set is zero.
			var figure = RenderMedia(frame with { Width = width ?? 0, Height = height ?? 0, AspectRatio = ratio ?? 0 }, RenderEnvironment.Online).QuerySelector("figure");
			var name = $"{frame.GetType().Name} {frame.Provider}";
			Assert.That(figure.GetAttribute("style"), Is.EqualTo(expectedFigure), name);
			Assert.That(figure.ClassList.Contains("ln-media-sized"), Is.EqualTo(expectedFigure != null), name);

			// The box stays as wide as its figure, so a narrow screen still scales it down.
			Assert.That(figure.QuerySelector(".ratio").GetAttribute("style"), Is.EqualTo(expectedFrame), name);
			Assert.That(figure.QuerySelector(".ratio").ClassName, Is.EqualTo("ratio ratio-16x9"), name);
		}
	}

	#endregion

	#region Covers

	/// <summary>Checks that a cover shows the part of its image that its position names, in every header that has a cover.</summary>
	/// <param name="position">The position, from the top (0) to the bottom (1), or null.</param>
	/// <param name="expected">The expected position in the style of the cover, or null for none.</param>
	[TestCase(null, null)]
	[TestCase(0d, "background-position:50% 0%")]
	[TestCase(0.5, "background-position:50% 50%")]
	[TestCase(0.25, "background-position:50% 25%")]
	[TestCase(1d, "background-position:50% 100%")]
	[TestCase(7d, "background-position:50% 100%")]
	[TestCase(-1d, "background-position:50% 0%")]
	public void ACoverShowsThePartItsPositionNames(double? position, string expected) {
		// The headers differ by theme, by whether the title is on the cover, by the kind of icon and by mode.
		const string image = "background-image:url('https://example.test/cover.png')";
		foreach (var themes in new[] { new[] { "default" }, ["default", "header_cover"] })
		foreach (var titleOnCover in new[] { false, true })
		foreach (var icon in new[] { null, "⭐", "https://example.test/icon.png" })
		foreach (var mode in new[] { RenderMode.ReadOnly, RenderMode.Editable }) {
			// A position that is not set is -1.
			var document = new Page {
				Title = "Covered",
				Cover = "https://example.test/cover.png",
				CoverPosition = position ?? double.NaN,
				TitleOnCover = titleOnCover,
				Icon = icon,
				Themes = themes
			};
			var html = new HtmlRenderer().Render(document, RendererTestData.CreateOptions() with { Mode = mode }).Html;
			var cover = new HtmlParser().ParseDocument(html).QuerySelector(".ln-cover");
			var style = cover.GetAttribute("style");
			var name = $"{string.Join("+", themes)} title:{titleOnCover} icon:{icon} {mode}";
			Assert.That(style, expected == null ? Does.EndWith(image) : Does.EndWith(image + ";" + expected), name);
		}
	}

	#endregion

	#region Columns

	/// <summary>Checks that columns without authored widths render as before, with nothing around them and nothing more on their row.</summary>
	[Test]
	public void ColumnsWithoutWidthsRenderAsBefore() {
		var parsed = Render(CreateColumns(null, null, null));
		Assert.That(parsed.QuerySelector("[data-ln-column-weights]"), Is.Null);
		Assert.That(parsed.QuerySelector(".row").Attributes.Length, Is.EqualTo(2));
		Assert.That(parsed.QuerySelectorAll(".row > .col-sm"), Has.Length.EqualTo(3));
		Assert.That(parsed.QuerySelectorAll(".row > .col-sm").Select(column => column.Attributes.Length), Is.All.EqualTo(1));
	}

	/// <summary>Checks that columns with authored widths share the row by their ratios, through the template the theme has for their number.</summary>
	[Test]
	public void ColumnsWithWidthsShareTheRowByTheirRatios() {
		var weighted = Render(CreateColumns(1, 2, 1)).QuerySelector(".row[data-ln-column-weights]");
		Assert.That(weighted.GetAttribute("style"), Is.EqualTo("--ln-column-1:1;--ln-column-2:2;--ln-column-3:1"));

		// The columns are still those of the theme, which stacks them on a narrow screen.
		Assert.That(weighted.QuerySelectorAll(":scope > .col-sm"), Has.Length.EqualTo(3));
		Assert.That(
			weighted.QuerySelectorAll(":scope > .col-sm").Select(column => column.TextContent.Trim()),
			Is.EqualTo(new[] { "Column 1", "Column 2", "Column 3" })
		);

		// The stylesheet turns each ratio into the share of the row that its column grows by.
		var session = new ThemeCatalog().CreateSession(["default"], RenderEnvironment.Offline, RenderMode.ReadOnly);
		var styles = session.Tokens["include://resources/local-notion/css/ln.css"].ToString();
		foreach (var column in Enumerable.Range(1, 12)) {
			Assert.That(styles, Does.Contain($".row[data-ln-column-weights] > :nth-child({column}) {{ flex-grow: var(--ln-column-{column}, 1); }}"));
		}
	}

	/// <summary>Checks that a column without a width, among columns that have one, takes the average of the others.</summary>
	[Test]
	public void AColumnWithoutAWidthTakesTheAverageOfTheOthers() {
		Assert.That(
			Render(CreateColumns(1, null, 3)).QuerySelector("[data-ln-column-weights]").GetAttribute("style"),
			Is.EqualTo("--ln-column-1:1;--ln-column-2:2;--ln-column-3:3")
		);
		Assert.That(Render(CreateColumns(0.25, 0.75)).QuerySelector("[data-ln-column-weights]").GetAttribute("style"), Is.EqualTo("--ln-column-1:0.25;--ln-column-2:0.75"));
	}

	/// <summary>Checks that the modifiers of a theme for columns still apply to columns with authored widths.</summary>
	[Test]
	public void TheColumnModifiersOfAThemeStillApplyToWeightedColumns() {
		// One modifier moves the point where columns go side by side, one aligns them and one animates them.
		string[] themes = ["default", "columns_middle", "columns_md", "animate_columns_flip"];
		var weighted = Render(CreateColumns(2, 1), themes: themes).QuerySelector(".row[data-ln-column-weights]");
		var plain = Render(CreateColumns(null, null), themes: themes).QuerySelector(".row");
		Assert.That(weighted.GetAttribute("style"), Is.EqualTo("--ln-column-1:2;--ln-column-2:1"));
		Assert.That(weighted.QuerySelectorAll(":scope > .col-md"), Has.Length.EqualTo(2));

		// The columns are what the theme renders for columns without widths, in a row that differs by its ratios alone.
		Assert.That(weighted.InnerHtml, Is.EqualTo(plain.InnerHtml));
		Assert.That(weighted.ClassName, Is.EqualTo(plain.ClassName));
		Assert.That(weighted.ParentElement.TagName, Is.EqualTo(plain.ParentElement.TagName));
		Assert.That(plain.FirstElementChild.Attributes.Length, Is.GreaterThan(1));
	}

	#endregion

	#region Tables

	/// <summary>Checks that a table without column widths renders as before, with nothing around it and no widths on its cells.</summary>
	[Test]
	public void ATableWithoutColumnWidthsRendersAsBefore() {
		var sized = CreateTable([]);
		var parsed = Render(sized);
		Assert.That(parsed.QuerySelector(".ln-table-scroll"), Is.Null);
		Assert.That(parsed.QuerySelectorAll("td[style]"), Is.Empty);

		// Widths that are all automatic are no widths.
		Assert.That(Render(CreateTable([null, null, null])).Body.InnerHtml, Is.EqualTo(parsed.Body.InnerHtml));
	}

	/// <summary>Checks that a table with column widths gives them to the cells of its first row, and scrolls instead of squeezing them.</summary>
	[Test]
	public void ATableWithColumnWidthsHasThemAndScrolls() {
		var parsed = Render(CreateTable([80, null, 400]));
		var rows = parsed.QuerySelectorAll(".ln-table-scroll > table > tbody > tr");
		Assert.That(rows, Has.Length.EqualTo(2));
		Assert.That(
			rows[0].QuerySelectorAll("td").Select(cell => cell.GetAttribute("style")),
			Is.EqualTo(new[] { "width:80px;min-width:80px", null, "width:400px;min-width:400px" })
		);

		// The first row fixes the columns, so the rows below carry nothing.
		Assert.That(rows[1].QuerySelectorAll("td[style]"), Is.Empty);

		// The header flags of the table are as before.
		Assert.That(rows[0].QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()), Is.EqualTo(new[] { "R1C1", "R1C2", "R1C3" }));
		Assert.That(rows[0].QuerySelector("td").ClassName, Is.EqualTo(Render(CreateTable([])).QuerySelector("tr > td").ClassName));
	}

	/// <summary>Checks that widths beyond the columns of a table are ignored, and that a table with fewer widths than columns leaves the rest automatic.</summary>
	[Test]
	public void ColumnWidthsThatDoNotMatchTheColumnsDegradeQuietly() {
		Assert.That(Render(CreateTable([100, 100, 100, 100, 100])).QuerySelectorAll("tr:first-child > td[style]"), Has.Length.EqualTo(3));
		Assert.That(
			Render(CreateTable([100])).QuerySelectorAll("tr:first-child > td").Select(cell => cell.HasAttribute("style")),
			Is.EqualTo(new[] { true, false, false })
		);
	}

	#endregion

	#region Auxiliary

	/// <summary>Renders a visual on its own and parses the result.</summary>
	/// <param name="node">The visual.</param>
	/// <param name="environment">The environment rendered for.</param>
	/// <param name="themes">The themes rendered with, or null for the default theme.</param>
	private static IDocument Render(Block node, RenderEnvironment environment = RenderEnvironment.Offline, string[] themes = null)
		=> new HtmlParser().ParseDocument(
			new HtmlRenderer().Render(
				new Page { Frame = false, Children = [node] },
				RendererTestData.CreateOptions() with { Environment = environment, Themes = themes ?? [] }
			).Html
		);

	/// <summary>Renders a media on its own and parses the result.</summary>
	/// <param name="media">The media.</param>
	/// <param name="environment">The environment rendered for.</param>
	/// <param name="themes">The themes rendered with, or null for the default theme.</param>
	private static IDocument RenderMedia(Media media, RenderEnvironment environment = RenderEnvironment.Offline, string[] themes = null)
		=> Render(media, environment, themes);

	/// <summary>Creates columns with the given ratios, each holding a paragraph that names its place.</summary>
	/// <param name="widths">The ratio of each column, or null for a column without one.</param>
	private static Columns CreateColumns(params double?[] widths)
		=> new() {
			// A column without a ratio has width zero.
			Children = widths.Select((width, index) => (Block)new Column {
				Width = width ?? 0,
				Children = [new Paragraph { Content = [$"Column {index + 1}"] }]
			}).ToArray()
		};

	/// <summary>Creates a table of two rows and three columns with the given column widths.</summary>
	/// <param name="widths">The width of each column, or null for an automatic one.</param>
	private static Table CreateTable(int?[] widths)
		=> new() {
			ColumnCount = 3,
			Header = TableHeader.Row,
			// An automatic column has width zero.
			Columns = widths.Select(width => new TableColumn { Width = width ?? 0 }).ToArray(),
			Rows = Enumerable.Range(1, 2).Select(row => new TableRow {
				Cells = Enumerable.Range(1, 3).Select(column => new TableCell { Content = [$"R{row}C{column}"] }).ToArray()
			}).ToArray()
		};

	/// <summary>Creates a media of the given kind without an address.</summary>
	/// <param name="type">The kind of the media.</param>
	private static Media CreateMedia(MediaType type)
		=> type switch {
			MediaType.Image => new Image(),
			MediaType.Video => new Video(),
			MediaType.Pdf => new Pdf(),
			MediaType.Embed => new Embed(),
			_ => throw new System.ArgumentOutOfRangeException(nameof(type))
		};

	#endregion

	#region Inner Types

	/// <summary>The kind of a media that a test draws, one for each media class.</summary>
	public enum MediaType {
		Image,
		Video,
		Pdf,
		Embed
	}

	#endregion
}
