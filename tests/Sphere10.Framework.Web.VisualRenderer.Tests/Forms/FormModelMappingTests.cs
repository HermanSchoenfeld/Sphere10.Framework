// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Web.VisualRenderer.Tests;

/// <summary>
/// The form model of <c>Sphere10.Framework.Data.Forms</c> and the renderer's visual model are distinct: the preparer maps a form's content to
/// visual blocks and its fields to views, the renderer's services add the drawing parts to the module's, and a page holds a form as an
/// <see cref="EmbeddedForm"/> that the form model reads and writes.
/// </summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class FormModelMappingTests {

	// A form with every kind of content among its fields.
	private const string Content = """
		<Form name="content">
		  <Section title="About">
		    <Heading level="2" id="Title">Hello <Bold>there</Bold></Heading>
		    <Paragraph id="Intro">Read the <Link url="https://example.test/terms">terms</Link> first.</Paragraph>
		    <Quote>Quoted</Quote>
		    <Divider />
		    <BulletedList><ListItem>One</ListItem><ListItem>Two</ListItem></BulletedList>
		    <NumberedList start="3"><ListItem>Three</ListItem></NumberedList>
		    <Image url="https://example.test/logo.png" alt="Logo" />
		    <Columns>
		      <Column width="2"><TextBox id="Name" label="Name" /></Column>
		      <Column width="1"><Paragraph>Beside</Paragraph></Column>
		    </Columns>
		  </Section>
		  <Submit text="Send" />
		</Form>
		""";

	/// <summary>Each block of content becomes the visual block of its kind with the same text, and a field among them its view.</summary>
	[Test]
	public void ContentBecomesVisualBlocks() {
		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		var view = services.GetRequiredService<FormPreparer>().Build(FormMarkup.Read(Content), FormMode.New);
		var children = view.Children.OfType<FormSectionView>().Single().Children;

		Assert.That(children.Select(child => child.GetType()), Is.EqualTo(new[] {
			typeof(Heading), typeof(Paragraph), typeof(Quote), typeof(Divider), typeof(BulletedList), typeof(NumberedList), typeof(Image), typeof(Columns)
		}));
		var heading = (Heading)children[0];
		Assert.That((heading.Id, heading.Level), Is.EqualTo(("Title", 2)));
		Assert.That(heading.Content[0], Is.EqualTo("Hello "));
		Assert.That(((Bold)heading.Content[1]).Content, Is.EqualTo(new object[] { "there" }));
		var link = ((Paragraph)children[1]).Content.OfType<Link>().Single();
		Assert.That(link.Url, Is.EqualTo("https://example.test/terms"));
		Assert.That(((BulletedList)children[4]).Items.Select(item => item.Content.Single()), Is.EqualTo(new object[] { "One", "Two" }));
		Assert.That(((NumberedList)children[5]).Start, Is.EqualTo(3));
		Assert.That(((Image)children[6]).Url, Is.EqualTo("https://example.test/logo.png"));
		var cells = ((Columns)children[7]).Children.Cast<Column>().ToArray();
		Assert.That(cells.Select(cell => cell.Width), Is.EqualTo(new[] { 2d, 1d }));
		Assert.That(cells[0].Children.Single(), Is.InstanceOf<InputView>());
		Assert.That(cells[1].Children.Single(), Is.InstanceOf<Paragraph>());
	}

	/// <summary>The renderer's services are the module's with the drawing parts, and a host that keeps no stores gets no processor.</summary>
	[Test]
	public void TheRenderingServicesAddTheDrawingParts() {
		var collection = new ServiceCollection().AddFormServices();
		using var services = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

		Assert.That(services.GetService<FormBinder>(), Is.Not.Null);
		Assert.That(services.GetService<FormPreparer>(), Is.Not.Null.And.SameAs(services.GetService<FormPreparer>()));
		Assert.That(services.GetService<FormContentWriter>(), Is.Not.Null);
		Assert.That(services.GetService<FormContentWriter>().Mapper, Is.SameAs(services.GetService<FormContentMapper>()));
		Assert.That(services.GetService<FormPreparer>().Mapper, Is.SameAs(services.GetService<FormContentMapper>()));
		Assert.That(services.GetServices<IVisualNodePreparer>().Single(), Is.SameAs(services.GetService<FormPreparer>()));
		Assert.That(services.GetService<VisualPagePreparer>(), Is.Not.Null);
		Assert.That(services.GetService<FormProcessor>(), Is.Null);
		Assert.That(new ServiceCollection().AddFormServices().AddFormServices().Count(descriptor => descriptor.ServiceType == typeof(IVisualNodePreparer)), Is.EqualTo(1));
	}

	/// <summary>
	/// A form a visitor fills in draws its captcha beside the button, and a section added for the captcha is not drawn empty, whether the
	/// form's own sections are hidden or not.
	/// </summary>
	[TestCase(false)]
	[TestCase(true)]
	public async Task TheCaptchaIsDrawnBesideTheButton(bool everySectionHidden) {
		var contact = """
			<Form name="contact">
			  <Section title="Your Details">
			    <TextBox id="Name" label="Name" />
			  </Section>
			  <Section title="Office" display="hidden"><HiddenField id="Desk" value="sales" /></Section>
			  <Submit text="Send" />
			</Form>
			""";
		if (everySectionHidden)
			contact = contact.Replace("<Section title=\"Your Details\">", "<Section title=\"Your Details\" display=\"hidden\">");
		var added = FormMarkup.Read(contact).WithCaptcha();
		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();

		var view = await services.GetRequiredService<FormPreparer>().PrepareAsync(added, new FormBindContext(), new FormViewOptions());

		Assert.That(view.SubmitCaptcha, Is.Not.Null);
		Assert.That(view.Children.OfType<FormSectionView>().Select(section => section.Children.Length), Has.All.GreaterThan(0));
	}

	/// <summary>A page holds a form, which the form model reads, and the page preparer replaces it with the form's view.</summary>
	[Test]
	public async Task APageHoldsAForm() {
		var read = VisualMarkup.Read("""
			<Page>
			  <Paragraph>Before</Paragraph>
			  <Form name="enquiry">
			    <Section title="You">
			      <TextBox id="Name" label="Name" />
			    </Section>
			  </Form>
			</Page>
			""");
		Assert.That(read.Problems, Is.Empty);
		var page = (Page)read.Root;
		var embedded = (EmbeddedForm)page.Children[1];
		Assert.That(embedded.Form.Name, Is.EqualTo("enquiry"));
		Assert.That(embedded.Form.GetAllFields().Single().Id, Is.EqualTo("Name"));

		// The page writes the form back as the form model writes it, and reads back the same form.
		var again = (EmbeddedForm)((Page)VisualMarkup.Read(VisualMarkup.Write(page)).Root).Children[1];
		Assert.That(again.Form.GetHash(), Is.EqualTo(embedded.Form.GetHash()));

		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		var prepared = await services.GetRequiredService<VisualPagePreparer>().PrepareAsync(page,
			VisualPrepareContext.Empty.With(new FormBindContext()).With(new FormViewOptions { Action = "https://forms.example.test/" }));
		var view = (FormView)prepared.Children[1];
		Assert.That((view.Name, view.Action), Is.EqualTo(("enquiry", "https://forms.example.test/")));
	}

	/// <summary>A problem inside a page's form is reported at its place in the page, and a field outside a form is refused.</summary>
	[Test]
	public void AFormsProblemsArePlacedInThePage() {
		var read = VisualMarkup.Read("""
			<Page>
			  <Form name="enquiry">
			    <Section>
			      <Nope />
			    </Section>
			  </Form>
			</Page>
			""");
		var problem = read.Problems.Single();
		Assert.That((problem.Line, problem.Column, problem.LeftOut), Is.EqualTo((4, 8, true)));
		Assert.That(problem.Message, Does.Contain("<Nope>"));

		var outside = VisualMarkup.Read("<Page><TextBox id=\"A\" /></Page>");
		Assert.That(outside.Problems.Select(item => item.Message), Has.Some.EqualTo("<TextBox> stands only inside a <Form>."));
	}

	/// <summary>
	/// A problem is placed where the author wrote it, in a start tag spread over lines, after single quotes and extra spaces, after an empty
	/// element written without a space, and in content with no page around it.
	/// </summary>
	[Test]
	public void AFormsProblemsKeepTheirExactPlaces() {
		var read = VisualMarkup.Read("""
			<Page>
			  <Form   name='enquiry'>
			    <Section>
			      <TextBox id="Name"
			               label="Name"
			               colour="red"/>
			      <Divider/><Nope />
			    </Section>
			  </Form>
			</Page>
			""");
		Assert.That(read.Root, Is.Not.Null);
		Assert.That(read.Problems.Select(problem => (problem.Line, problem.Column, problem.Message)), Is.EqualTo(new[] {
			(6, 16, "<TextBox> has no attribute colour. It is left out."),
			(7, 18, "<Nope> is not allowed in <Section>. It is left out.")
		}));

		var content = VisualMarkup.Read("<Paragraph>Before</Paragraph><Form name=\"a\"><Section><Nope /></Section></Form>");
		Assert.That(content.Problems.Single().Column, Is.EqualTo(55));
	}

	/// <summary>
	/// A page whose form cannot be read is not read, as before the form had a reader of its own, and names the form's problem at its place.
	/// A block that holds no form is neither prepared nor written.
	/// </summary>
	[Test]
	public async Task AFormThatCannotBeReadLeavesNoPage() {
		var read = VisualMarkup.Read("""
			<Page>
			  <Paragraph>Before</Paragraph>
			  <Form><Section><TextBox id="a" required="maybe"/></Section></Form>
			</Page>
			""");
		Assert.That(read.Root, Is.Null);
		Assert.That(read.Problems.Where(problem => problem.Severity == VisualMarkupSeverity.Error).Select(problem => problem.Line), Has.Some.EqualTo(3));

		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		Assert.That(async () => await services.GetRequiredService<FormPreparer>().PrepareAsync(new EmbeddedForm(), VisualPrepareContext.Empty), Throws.InvalidOperationException);
		Assert.That(() => VisualMarkup.Write(new Page { Children = [new EmbeddedForm()] }), Throws.InvalidOperationException);
		await Task.CompletedTask;
	}

	/// <summary>
	/// A form in a page is read as a form read alone is: its older shapes become current ones and the fields written inside a wrapper are
	/// kept, so the page draws the same form and posts the same hash.
	/// </summary>
	[Test]
	public void AnOlderFormInAPageIsTheFormReadAlone() {
		const string older = """
			<Form name="older">
			  <Section title="About you">
			    <Fields>
			      <Label id="Intro">Tell us about yourself.</Label>
			      <TextBox id="Name" label="Name" />
			      <HtmlBox text="Terms" url="https://example.test/terms" />
			    </Fields>
			  </Section>
			</Form>
			""";
		var alone = FormMarkup.Read(older);
		var read = VisualMarkup.Read("<Page>\n" + older + "\n</Page>");
		var inPage = ((EmbeddedForm)((Page)read.Root).Children.Single()).Form;

		Assert.That(inPage.GetAllFields().Select(field => field.Id), Is.EqualTo(new[] { "Name" }));
		Assert.That(inPage.GetAllBlocks().OfType<FormParagraph>().Count(), Is.EqualTo(2));
		Assert.That(inPage.GetHash(), Is.EqualTo(alone.GetHash()));
	}

	/// <summary>A host's mapper may leave out a cell or a list item, or draw an item as another block, and the form is still drawn.</summary>
	[Test]
	public void AMapperMayLeaveOutACellOrAnItem() {
		var services = new ServiceCollection();
		services.AddSingleton<FormContentMapper, LeavingOutMapper>();
		using var provider = services.AddFormServices().BuildServiceProvider();
		var view = provider.GetRequiredService<FormPreparer>().Build(FormMarkup.Read("""
			<Form name="left-out">
			  <Section>
			    <Columns>
			      <Column id="Hidden"><Paragraph>Gone</Paragraph></Column>
			      <Column><TextBox id="Name" label="Name" /></Column>
			    </Columns>
			    <BulletedList><ListItem id="Hidden">Gone</ListItem><ListItem id="Other">Other</ListItem><ListItem>Kept</ListItem></BulletedList>
			  </Section>
			</Form>
			"""), FormMode.New);
		var children = view.Children.OfType<FormSectionView>().Single().Children;

		Assert.That(((Columns)children[0]).Children.Single(), Is.InstanceOf<Column>());
		Assert.That(((BulletedList)children[1]).Items.Select(item => item.Content.Single()), Is.EqualTo(new object[] { "Kept" }));
	}

	// Leaves out the blocks named Hidden, and draws the item named Other as a paragraph.
	private sealed class LeavingOutMapper : FormContentMapper {
		public override Block Map(FormBlock block, Block[] children)
			=> block.Id switch {
				"Hidden" => null,
				"Other" => new Paragraph { Content = ["Other"] },
				_ => base.Map(block, children)
			};
	}
}
