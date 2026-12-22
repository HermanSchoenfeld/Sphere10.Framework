// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using NUnit.Framework;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class VisualMarkupTests {

	[Test]
	public void ContentWithoutARootIsReadIntoAPage() {
		var result = VisualMarkup.Read("<Heading level=\"2\">Title</Heading>\n<Paragraph>Text</Paragraph>");

		Assert.That(result.Problems, Is.Empty);
		Assert.That(result.IsImplicit, Is.True);
		var page = (Page)result.Root;
		Assert.That(page.Children, Has.Length.EqualTo(2));
		Assert.That(page.Children[0], Is.TypeOf<Heading>().With.Property(nameof(Heading.Level)).EqualTo(2));
		Assert.That(((Heading)page.Children[0]).Content, Is.EqualTo(new object[] { "Title" }));
	}

	[Test]
	public void APageAtTheRootIsThePage() {
		var result = VisualMarkup.Read("<?xml version=\"1.0\"?>\n<Page title=\"Home\" themes=\"default site\"><Paragraph>Text</Paragraph></Page>");

		Assert.That(result.Problems, Is.Empty);
		Assert.That(result.IsImplicit, Is.False);
		var page = (Page)result.Root;
		Assert.That(page.Title, Is.EqualTo("Home"));
		Assert.That(page.Themes, Is.EqualTo(new[] { "default", "site" }));
		Assert.That(page.Children.Single(), Is.TypeOf<Paragraph>());
	}

	[Test]
	public void InlineElementsNestInOrder() {
		var paragraph = ReadOne<Paragraph>("<Paragraph>Read <Link url=\"https://formfiddle.com\">the <Bold>guide</Bold></Link> or ask <Person email=\"a@b.c\">Ada</Person>.<Break /></Paragraph>");

		Assert.That(paragraph.Content, Has.Length.EqualTo(6));
		Assert.That(paragraph.Content[0], Is.EqualTo("Read "));
		var link = (Link)paragraph.Content[1];
		Assert.That(link.Url, Is.EqualTo("https://formfiddle.com"));
		Assert.That(link.Content[0], Is.EqualTo("the "));
		Assert.That(((Bold)link.Content[1]).Content, Is.EqualTo(new object[] { "guide" }));
		Assert.That(paragraph.Content[2], Is.EqualTo(" or ask "));
		Assert.That(paragraph.Content[3], Is.TypeOf<Person>().With.Property(nameof(Person.Name)).EqualTo("Ada").And.Property(nameof(Person.Email)).EqualTo("a@b.c"));
		Assert.That(paragraph.Content[4], Is.EqualTo("."));
		Assert.That(paragraph.Content[5], Is.TypeOf<Break>());
	}

	[Test]
	public void TheSpaceBetweenTwoInlineElementsIsKept() {
		var paragraph = ReadOne<Paragraph>("<Paragraph><Bold>a</Bold> <Bold>b</Bold></Paragraph>");

		Assert.That(paragraph.Content, Has.Length.EqualTo(3));
		Assert.That(paragraph.Content[1], Is.EqualTo(" "));
	}

	[Test]
	public void SpacesOnOneLineAreKept() {
		var paragraph = ReadOne<Paragraph>("<Paragraph> two  spaces </Paragraph>");

		Assert.That(paragraph.Content, Is.EqualTo(new object[] { " two  spaces " }));
	}

	[Test]
	public void WhitespaceWithALineBreakIsLayout() {
		var paragraph = ReadOne<Paragraph>("<Paragraph>\n    A paragraph written\n    over two lines and\n    <Bold>bold</Bold>\n</Paragraph>");

		Assert.That(paragraph.Content, Has.Length.EqualTo(2));
		Assert.That(paragraph.Content[0], Is.EqualTo("A paragraph written over two lines and "));
		Assert.That(((Bold)paragraph.Content[1]).Content, Is.EqualTo(new object[] { "bold" }));
	}

	[Test]
	public void CodeKeepsItsTextWithoutItsIndentation() {
		var code = ReadOne<CodeBlock>("<CodeBlock language=\"CSharp\">\n    if (x)\n      y();\n  </CodeBlock>");

		Assert.That(code.Code, Is.EqualTo("if (x)\n  y();"));
	}

	[Test]
	public void CodeOnTheSameLineIsKeptAsWritten() {
		var code = ReadOne<CodeBlock>("<CodeBlock>  a\n b</CodeBlock>");

		Assert.That(code.Code, Is.EqualTo("  a\n b"));
	}

	[Test]
	public void ATextBlockHoldsTextAndBlocks() {
		var callout = ReadOne<Callout>("<Callout icon=\"💡\">Note <Paragraph>Inside</Paragraph></Callout>");

		Assert.That(callout.Icon, Is.EqualTo("💡"));
		Assert.That(callout.Content, Is.EqualTo(new object[] { "Note " }));
		Assert.That(callout.Children.Single(), Is.TypeOf<Paragraph>());
	}

	[Test]
	public void ARecordsValuesNameTheirProperties() {
		var database = ReadOne<Database>(
			"""
			<Database title="Releases">
			  <Properties><Property key="name" label="Name" title="true" /><Property key="state" label="State" type="select" /></Properties>
			  <Record key="r1" title="3.2.7"><ChoiceValue property="state"><Choice color="Green">Released</Choice></ChoiceValue></Record>
			</Database>
			"""
		);

		var record = database.Records.Single();
		Assert.That(record.GetValue(database.Properties[0], 0), Is.TypeOf<EmptyValue>());
		var state = (ChoiceValue)record.GetValue(database.Properties[1], 1);
		Assert.That(state.Choices.Single().Label, Is.EqualTo("Released"));
		Assert.That(state.Choices.Single().Color, Is.EqualTo(Color.Green));
	}

	[Test]
	public void AnUnknownElementIsReportedAtItsPlace() {
		var result = VisualMarkup.Read("<Page>\n  <Sektion />\n</Page>");

		var problem = result.Problems.Single();
		Assert.That(problem.Severity, Is.EqualTo(VisualMarkupSeverity.Error));
		Assert.That((problem.Line, problem.Column), Is.EqualTo((2, 4)));
		Assert.That(problem.Message, Does.Contain("<Sektion>"));
		Assert.That(result.Root, Is.Not.Null);
	}

	[Test]
	public void AnUnknownAttributeIsReportedAtItsPlace() {
		var result = VisualMarkup.Read("<Paragraph\n  colour=\"Red\">x</Paragraph>");

		var problem = result.Problems.Single();
		Assert.That(problem.Line, Is.EqualTo(2));
		Assert.That(problem.Message, Does.Contain("colour"));
	}

	[Test]
	public void APlaceOnTheFirstLineOfContentIsTheAuthorsPlace() {
		var result = VisualMarkup.Read("<Paragraph colour=\"Red\">x</Paragraph>");

		Assert.That((result.Problems.Single().Line, result.Problems.Single().Column), Is.EqualTo((1, 12)));
	}

	[Test]
	public void ABadValueStopsTheReadAtItsPlace() {
		var result = VisualMarkup.Read("<Paragraph\n  color=\"Purpel\">x</Paragraph>");

		Assert.That(result.Root, Is.Null);
		var problem = result.Problems.Single();
		Assert.That(problem.Line, Is.EqualTo(2));
		Assert.That(problem.Message, Does.Contain("Purpel"));
	}

	[Test]
	public void MarkupThatIsNotWellFormedIsReported() {
		var result = VisualMarkup.Read("<Paragraph>x</Paragraf>");

		Assert.That(result.Root, Is.Null);
		Assert.That(result.Problems.Single().Line, Is.EqualTo(1));
	}

	[Test]
	public void TextInAnElementWithoutTextIsAWarning() {
		var result = VisualMarkup.Read("<Columns>stray<Column /></Columns>");

		Assert.That(result.Problems.Single().Severity, Is.EqualTo(VisualMarkupSeverity.Warning));
		Assert.That(result.Problems.Single().Message, Does.Contain("stray"));
	}

	[Test]
	public void ADocumentTypeIsRefused() {
		var result = VisualMarkup.Read("<!DOCTYPE Page [<!ENTITY x \"y\">]><Page><Paragraph>&x;</Paragraph></Page>");

		Assert.That(result.Root, Is.Null);
		Assert.That(result.HasErrors, Is.True);
	}

	[Test]
	public void ANamespacedTypeIsRefused() {
		var result = VisualMarkup.Read("<Page xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Paragraph xsi:type=\"Html\" /></Page>");

		Assert.That(result.Root, Is.Null);
		Assert.That(result.Problems.Single().Message, Does.Contain("namespace"));
	}

	[TestCase("<Html>&lt;b&gt;x&lt;/b&gt;</Html>", "Html")]
	[TestCase("<Template name=\"x\" />", "Template")]
	[TestCase("<Database title=\"x\" />", "Database")]
	[TestCase("<Embed url=\"https://example.test\" />", "Embed")]
	public void SafeMarkupLeavesOutElementsThatRunOrFetchContent(string markup, string element) {
		var result = VisualMarkup.Read(markup, VisualMarkupOptions.Safe);

		Assert.That(result.Problems.Single().Message, Is.EqualTo($"<{element}> is not allowed in safe markup. It is left out."));
		Assert.That(((Page)result.Root).Children, Is.Empty);
		Assert.That(VisualMarkup.Read(markup).Problems, Is.Empty);
	}

	[TestCase("javascript:alert(1)")]
	[TestCase("data:text/html,x")]
	[TestCase("/relative")]
	public void SafeMarkupRefusesALinkThatIsNotWebMailOrAnchor(string url) {
		var result = VisualMarkup.Read($"<Paragraph><Link url=\"{url}\">x</Link></Paragraph>", VisualMarkupOptions.Safe);

		Assert.That(result.HasErrors, Is.True);
		Assert.That(result.Problems.Single().Message, Does.Contain("url"));
	}

	[TestCase("https://example.test/a")]
	[TestCase("http://example.test/a")]
	[TestCase("mailto:a@b.c")]
	[TestCase("#section")]
	public void SafeMarkupAcceptsWebMailAndAnchorLinks(string url) {
		var result = VisualMarkup.Read($"<Paragraph><Link url=\"{url}\">x</Link></Paragraph>", VisualMarkupOptions.Safe);

		Assert.That(result.Problems, Is.Empty);
	}

	[Test]
	public void SafeMarkupRefusesAnEmbeddedPage() {
		var result = VisualMarkup.Read("<ReferenceBlock url=\"https://example.test\" label=\"x\" embedded=\"true\" />", VisualMarkupOptions.Safe);

		Assert.That(result.Problems.Single().Message, Does.Contain("embedded"));
	}

	[Test]
	public void SafeMarkupRefusesAToken() {
		var result = VisualMarkup.Read("<Page><Tokens><Token name=\"html_head_end\">&lt;script&gt;x()&lt;/script&gt;</Token></Tokens></Page>", VisualMarkupOptions.Safe);

		Assert.That(result.HasErrors, Is.True);
		Assert.That(result.Root, Is.Null);
	}

	[Test]
	public void SafeMarkupRefusesAPictureThatIsNotOnTheWeb() {
		var result = VisualMarkup.Read("<Image url=\"https://example.test/a.png\" /><Callout icon=\"javascript:x\">x</Callout><Callout icon=\"🙂\">y</Callout>", VisualMarkupOptions.Safe);

		Assert.That(result.Problems.Single().Message, Does.Contain("icon"));
	}

	[Test]
	public void AThemeNoProviderHoldsIsAWarning() {
		var options = new VisualMarkupOptions { Themes = new ThemeCatalog() };

		var result = VisualMarkup.Read("<Page themes=\"default no_such_theme\"><Paragraph>x</Paragraph></Page>", options);

		var problem = result.Problems.Single();
		Assert.That(problem.Severity, Is.EqualTo(VisualMarkupSeverity.Warning));
		Assert.That(problem.Message, Does.Contain("no_such_theme"));
	}

	[Test]
	public void WritingLeavesOutValuesThatAreNotSet() {
		var markup = VisualMarkup.WriteContent([new Columns { Children = [new Column(), new Column { Width = 0.5 }] }, new Image { Url = "a.png" }]);

		Assert.That(markup, Is.EqualTo("<Columns>\n  <Column />\n  <Column width=\"0.5\" />\n</Columns>\n<Image url=\"a.png\" />"));
	}

	[Test]
	public void WritingPutsATextBlocksBlocksAfterItsText() {
		var markup = VisualMarkup.WriteContent([new Callout { Icon = "💡", Content = ["Note ", new Bold { Content = ["this"] }], Children = [new Paragraph { Content = ["Inside"] }] }]);

		Assert.That(markup, Is.EqualTo("<Callout icon=\"💡\">Note <Bold>this</Bold>\n  <Paragraph>Inside</Paragraph>\n</Callout>"));
		Assert.That(VisualMarkup.WriteContent(((Page)VisualMarkup.Read(markup).Root).Children), Is.EqualTo(markup));
	}

	[Test]
	public void WritingALineBreakInTextWritesABreak() {
		var markup = VisualMarkup.WriteContent([new Paragraph { Content = ["one\ntwo"] }]);

		Assert.That(markup, Is.EqualTo("<Paragraph>one<Break />two</Paragraph>"));
	}

	[Test]
	public void ThePageOfTheRendererTestsReadsBackTheSame() => AssertRoundTrip(RendererTestData.CreateDocument());

	[Test]
	public void APageWithADatabaseReadsBackTheSame() => AssertRoundTrip(new Page { Title = "Data", Children = [DatabaseViewTestData.CreateDatabase()] });

	[Test]
	public void APageWithEveryPartReadsBackTheSame() => AssertRoundTrip(
		new SectionedPage {
			Title = "Sections",
			Themes = ["default"],
			Header = new Header { Title = "Hello", Separator = "curve_down", Themes = ["default"], Children = [new Paragraph { Content = ["Lead"] }] },
			NavBar = new NavBar { ShowTitle = false, Children = [new Paragraph { Content = [new Link { Url = "/", Content = ["Home"] }] }] },
			Footer = new Footer { ShowTitle = false, Children = [new Paragraph { Content = ["©"] }] },
			Created = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.FromHours(10)),
			Sections = [
				new Section { Title = "One", Separator = "line_up", Children = [new Columns { Children = [new Column { Width = 0.25, Children = [new Paragraph { Content = ["Left"] }] }, new Column()] }] },
				new Section {
					Title = "Two",
					Children = [
						new Template { Name = "articles_summaries", Tokens = [new Token { Name = "total_count", Value = "1" }], Slots = [new Slot { Name = "summaries", Children = [new Paragraph { Content = ["Slot"] }] }] },
						new Table { Header = TableHeader.Row, Columns = [new TableColumn { Width = 120 }], Rows = [new TableRow { Cells = [new TableCell { Content = ["A"] }, new TableCell { Content = [new Bold { Content = ["B"] }] }] }] },
						new Toggle { Summary = new RichText { Content = ["More"] }, Children = [new CodeBlock { Language = CodeLanguage.CSharp, Code = "if (x)\n  y();" }] }
					]
				}
			]
		}
	);

	[Test]
	public void AListingOfArticlesReadsBackTheSame() => AssertRoundTrip(ComposedPageTestData.CreateArticles());

	[Test]
	public void ALibraryListingReadsBackTheSame() => AssertRoundTrip(ComposedPageTestData.CreateLibraryListing());

	[Test]
	public void ALibrarysOwnListingReadsBackTheSame() => AssertRoundTrip(ComposedPageTestData.CreateLibraryRoot());

	[Test]
	public void APageOfALibraryReadsBackTheSame() => AssertRoundTrip(ComposedPageTestData.CreateLibraryArticle());

	[Test]
	public void AGalleryReadsBackTheSame() => AssertRoundTrip(ComposedPageTestData.CreateGallery());

	[Test]
	public void EveryKindOfValueReadsBackTheSame() => AssertRoundTrip(new Page {
		Title = "Values",
		Children = [new Database {
			Title = "Values",
			Properties = [
				new Property { Key = "title", Label = "Name", Title = true },
				new Property { Key = "ref", Label = "Related", Type = "relation" },
				new Property { Key = "roll", Label = "Rollup", Type = "rollup" },
				new Property { Key = "formula", Label = "Formula", Type = "formula" },
				new Property { Key = "other", Label = "Other", Type = "button" }
			],
			Records = [new Record {
				Title = "One",
				Values = [
					new TextValue { Property = "title", Content = ["One"] },
					new ReferenceValue { Property = "ref", References = [new Reference { Url = "/two", Label = "Two" }] },
					new CompoundValue { Property = "roll", Values = [new TextValue { Content = ["a"] }, new NumberValue { Number = 2 }] },
					new ComputedValue { Property = "formula", Value = new NumberValue { Number = 4.5 } },
					new UnsupportedValue { Property = "other", Text = "Press", Diagnostic = "Buttons are not drawn." }
				]
			}]
		}]
	});

	private static T ReadOne<T>(string markup) where T : Block {
		var result = VisualMarkup.Read(markup);
		Assert.That(result.Problems, Is.Empty, string.Join(Environment.NewLine, result.Problems));
		return (T)((Page)result.Root).Children.Single();
	}

	// A page reads back the same when its markup is written again unchanged and it draws the same HTML.
	private static void AssertRoundTrip(PageBase page) {
		var markup = VisualMarkup.Write(page);
		var result = VisualMarkup.Read(markup);
		Assert.That(result.Problems, Is.Empty, string.Join(Environment.NewLine, result.Problems));
		var read = (PageBase)result.Root;
		Assert.That(VisualMarkup.Write(read), Is.EqualTo(markup));
		IRenderer<HtmlRenderResult> renderer = new HtmlRenderer();
		Assert.That(renderer.Render(read, RendererTestData.CreateOptions()).Html, Is.EqualTo(renderer.Render(page, RendererTestData.CreateOptions()).Html), markup);
	}
}
