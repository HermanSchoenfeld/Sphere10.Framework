// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Threading.Tasks;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// A form's success message, and any content that speaks of a submission, is filled with the answers and drawn by the server: an answer
/// goes in as text, a choice by the text of its option, a link takes an escaped answer, and the form draws blocks among its fields.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormContentWriterTests {

	// The renderer's built-in themes, since these tests start no Framework.
	private static readonly ThemeCatalog Themes = new(new BuiltInThemeProvider());

	private const string Enquiry = """
		<Form name="enquiry" title="Enquiry">
		  <Section id="About">
		    <Fields>
		      <TextBox id="FirstName" label="First name" />
		      <Paragraph>We answer within a day.</Paragraph>
		      <EmailBox id="Email" label="Email" />
		      <DropDownList id="Size" label="Size">
		        <Option value="s">Small</Option>
		        <Option value="l">Large</Option>
		      </DropDownList>
		    </Fields>
		  </Section>
		  <Success>
		    <Heading level="2">Thanks, {FirstName}</Heading>
		    <Paragraph>We will reply to <Bold>{Email}</Bold> about the {Size} plan in {Nowhere}.</Paragraph>
		    <Paragraph><Link url="https://example.test/track?email={Email}">Track it</Link></Paragraph>
		  </Success>
		</Form>
		""";

	/// <summary>The success message names the visitor's answers, and what the visitor typed is never read as markup.</summary>
	[Test]
	public async Task TheSuccessMessageIsFilledWithTheAnswers() {
		// Bind the answers, one of which looks like markup.
		var (writer, form) = await BindAsync(new FormValues { ["FirstName"] = "<i>Ada</i>", ["Email"] = "ada+forms@example.test", ["Size"] = "l" });
		var html = writer.WriteSuccessHtml(form);
		var page = new HtmlParser().ParseDocument(html);

		// The heading holds the name as text, the choice is its option's text and an unknown token is left as it was written.
		Assert.That(page.QuerySelector("h2")?.TextContent.Trim(), Is.EqualTo("Thanks, <i>Ada</i>"));
		Assert.That(page.QuerySelector("i"), Is.Null);
		Assert.That(page.QuerySelector("b, strong")?.TextContent, Is.EqualTo("ada+forms@example.test"));
		Assert.That(page.Body.TextContent, Does.Contain("about the Large plan in {Nowhere}."));

		// The link takes the answer as a part of its address.
		Assert.That(page.QuerySelector("a")?.GetAttribute("href"), Is.EqualTo("https://example.test/track?email=ada%2Bforms%40example.test"));
	}

	/// <summary>The same content can be drawn as plain text, as an email's text part is.</summary>
	[Test]
	public async Task TheSuccessMessageIsAlsoPlainText() {
		var (writer, form) = await BindAsync(new FormValues { ["FirstName"] = "Ada", ["Email"] = "ada@example.test", ["Size"] = "s" });
		var text = writer.WriteSuccessText(form);
		Assert.That(text, Does.Contain("Thanks, Ada"));
		Assert.That(text, Does.Contain("We will reply to ada@example.test about the Small plan"));
		Assert.That(text, Does.Not.Contain("<"));
	}

	/// <summary>
	/// An email's body is content its author writes without a page, read with the safe elements into an implicit page, and its HTML and
	/// text parts are both drawn from that content with the answers filled in.
	/// </summary>
	[Test]
	public async Task AnEmailBodyIsContentWithBothParts() {
		// Read a body as an author writes it, and bind the answers.
		var read = VisualMarkup.Read("""
			<Heading level="2">New enquiry from {FirstName}</Heading>
			<BulletedList><ListItem>Email: {Email}</ListItem><ListItem>Size: {Size}</ListItem></BulletedList>
			""", VisualMarkupOptions.Safe);
		var (writer, form) = await BindAsync(new FormValues { ["FirstName"] = "Ada & Co", ["Email"] = "ada@example.test", ["Size"] = "s" });
		var content = ((Page)read.Root).Children;

		// Both parts say the same, the HTML with the answer encoded and the text as it was typed.
		var html = writer.WriteHtml(content, form);
		var text = writer.WriteText(content, form);
		Assert.That(read.Problems, Is.Empty);
		Assert.That(new HtmlParser().ParseDocument(html).QuerySelectorAll("li").Select(item => item.TextContent.Trim()), Is.EqualTo(new[] { "Email: ada@example.test", "Size: Small" }));
		Assert.That(html, Does.Contain("Ada &amp; Co"));
		Assert.That(text, Does.Contain("New enquiry from Ada & Co"));
		Assert.That(text, Does.Contain("Size: Small"));
	}

	/// <summary>
	/// The tokens are the answers and what the host adds to them. A stranger who writes the content reads no value of the host through a
	/// token that the registered resolvers would know.
	/// </summary>
	[Test]
	public async Task OnlyTheAnswersAndTheHostsTokensAreFilled() {
		// Add a token of the host's to the answers, and write tokens that the resolvers of the Framework know.
		var read = VisualMarkup.Read("<Paragraph>{FirstName} sent it from {PageUrl} in {CurrentYear} at {StartPath}.</Paragraph>", VisualMarkupOptions.Safe);
		var (writer, form) = await BindAsync(new FormValues { ["FirstName"] = "Ada" });
		var answers = writer.GetAnswers(form).ToDictionary(pair => pair.Key, pair => pair.Value);
		answers["PageUrl"] = "https://example.test/contact";
		var text = writer.WriteText(((Page)read.Root).Children, answers);

		// The answer and the host's token are filled, and the others stay as they were written.
		Assert.That(text, Is.EqualTo("Ada sent it from https://example.test/contact in {CurrentYear} at {StartPath}."));
	}

	/// <summary>The cells of a table are filled, as an email that lists the answers in one has them.</summary>
	[Test]
	public async Task TheCellsOfATableAreFilled() {
		var read = VisualMarkup.Read("""
			<Table header="Column">
			  <TableRow><TableCell>Email</TableCell><TableCell>{Email}</TableCell></TableRow>
			  <TableRow><TableCell>Size</TableCell><TableCell><Bold>{Size}</Bold></TableCell></TableRow>
			</Table>
			""", VisualMarkupOptions.Safe);
		var (writer, form) = await BindAsync(new FormValues { ["Email"] = "ada@example.test", ["Size"] = "l" });
		var page = new HtmlParser().ParseDocument(writer.WriteHtml(((Page)read.Root).Children, form));
		Assert.That(read.Problems, Is.Empty);
		Assert.That(page.QuerySelectorAll("td, th").Select(cell => cell.TextContent.Trim()), Is.EqualTo(new[] { "Email", "ada@example.test", "Size", "Large" }));
	}

	/// <summary>A form without a success message has none to write, and the host shows the one-line message.</summary>
	[Test]
	public async Task AFormWithoutASuccessMessageWritesNone() {
		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		var form = await services.GetRequiredService<FormBinder>().BindAsync(FormMarkup.Read("<Form name=\"plain\"><Section><Fields><TextBox id=\"A\" /></Fields></Section></Form>"), new FormBindContext());
		var writer = new FormContentWriter(Themes);
		Assert.That(writer.WriteSuccessHtml(form), Is.Null);
		Assert.That(writer.WriteSuccessText(form), Is.Null);
	}

	/// <summary>Filling leaves the form as its author wrote it.</summary>
	[Test]
	public async Task FillingLeavesTheContentAsWritten() {
		var (writer, form) = await BindAsync(new FormValues { ["FirstName"] = "Ada" });
		var filled = writer.Fill(form.Success.Children, form);
		Assert.That(((Heading)filled[0]).Content, Is.EqualTo(new object[] { "Thanks, Ada" }));
		Assert.That(((FormHeading)form.Success.Children[0]).Content, Is.EqualTo(new object[] { "Thanks, {FirstName}" }));
	}

	/// <summary>A paragraph written among the fields is drawn in its place between them.</summary>
	[Test]
	public async Task ABlockAmongTheFieldsIsDrawnInItsPlace() {
		// Prepare the form to fill in and draw it.
		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		var view = await services.GetRequiredService<FormPreparer>().PrepareAsync(FormMarkup.Read(Enquiry), new FormBindContext(), new FormViewOptions { Action = "https://forms.example.test/" });
		var page = new HtmlParser().ParseDocument(new HtmlRenderer(Themes).RenderSnippet(view).Html);

		// The paragraph stands after the first field and before the second, and the success message is not drawn with the form.
		var order = page.QuerySelectorAll("[data-ln-form-field], p")
			.Select(element => element.LocalName == "p" ? element.TextContent.Trim() : element.QuerySelector("[name]")?.GetAttribute("name"))
			.Where(text => !string.IsNullOrEmpty(text))
			.ToArray();
		Assert.That(order, Is.SupersetOf(new[] { "FirstName", "We answer within a day.", "Email" }));
		Assert.That(System.Array.IndexOf(order, "We answer within a day."), Is.GreaterThan(System.Array.IndexOf(order, "FirstName")).And.LessThan(System.Array.IndexOf(order, "Email")));
		Assert.That(page.Body.TextContent, Does.Not.Contain("Thanks,"));
	}

	// The writer and the enquiry bound with some answers.
	private static async Task<(FormContentWriter Writer, Form Form)> BindAsync(FormValues values) {
		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		var form = await services.GetRequiredService<FormBinder>().BindAsync(FormMarkup.Read(Enquiry), new FormBindContext { Values = values });
		return (new FormContentWriter(Themes), form);
	}
}
