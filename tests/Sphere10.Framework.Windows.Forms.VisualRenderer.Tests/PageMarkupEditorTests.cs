// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The page editor's build step, which reads page markup, lists its problems at their lines and columns and draws the page, and the step
/// a product overrides to finish the page. The step is checked without the browser engine, and one test reads a preview back through it.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class PageMarkupEditorTests {
	private const string ContactPage = """
		<Page title="Contact us">
			<Heading level="2">Talk to us</Heading>
			<Paragraph>We reply within <Bold>one working day</Bold>.</Paragraph>
		</Page>
		""";

	/// <summary>Markup without problems gives the drawn page, whose theme files are served from the document's memory.</summary>
	[Test]
	public void GoodMarkupGivesTheDrawnPage() => VisualRendererTestHost.Run(async _ => {
		// The step reads and draws
		var resources = new RecordingResources();
		using var editor = new ExposedPageEditor { Themes = VisualRendererTestHost.CreateThemes(), Resources = resources };
		var preview = await editor.BuildAsync(ContactPage);
		Assert.That(preview.Problems, Is.Empty);
		Assert.That(preview.Document, Is.Not.Null);
		Assert.That(preview.Document.Resources, Is.SameAs(resources));

		// The page is what the document answers its own address with, and every theme file the page names is among its assets
		var page = preview.Document.GetResponse("GET", VisualRendererDocument.Url);
		Assert.That(page.IsSuccess, Is.True);
		var html = Encoding.UTF8.GetString(page.Content.Span);
		Assert.That(html, Does.Contain("Talk to us").And.Contain("one working day").And.Contain("Contact us"));
		var named = Regex.Matches(html, "(?:href|src)=\"(assets/[^\"]+)\"").Select(match => match.Groups[1].Value).ToArray();
		Assert.That(named, Is.Not.Empty);
		foreach (var address in named)
			Assert.That(preview.Document.GetResponse("GET", VisualRendererDocument.BaseUrl + address).IsSuccess, Is.True, address);
		Assert.That(resources.Asked, Is.Empty);
	});

	/// <summary>Markup that cannot be read gives no page, and one error at the line and column where its reader stopped.</summary>
	[Test]
	public void MarkupThatCannotBeReadGivesAnErrorAtItsPlace() => VisualRendererTestHost.Run(async _ => {
		// The paragraph's end tag is misspelt on the second line
		using var editor = new ExposedPageEditor { Themes = VisualRendererTestHost.CreateThemes() };
		var preview = await editor.BuildAsync("<Page title=\"A\">\n\t<Paragraph>x</Paragrap>\n</Page>");
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems, Has.Length.EqualTo(1));
		Assert.That(preview.Problems[0].Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(preview.Problems[0].IsError, Is.True);
		Assert.That(preview.Problems[0].Line, Is.EqualTo(2));
		Assert.That(preview.Problems[0].Column, Is.EqualTo(16));
		Assert.That(preview.Problems[0].Message, Does.Contain("Paragraph"));
	});

	/// <summary>A part the reader leaves out is a warning at its place, and the page is drawn without it.</summary>
	[Test]
	public void APartThatIsLeftOutIsAWarningAndThePageIsDrawn() => VisualRendererTestHost.Run(async _ => {
		// The third line holds an element the vocabulary does not know
		using var editor = new ExposedPageEditor { Themes = VisualRendererTestHost.CreateThemes() };
		var preview = await editor.BuildAsync("<Page title=\"A\">\n\t<Paragraph>kept</Paragraph>\n\t<Nonsense a=\"1\" />\n</Page>");
		Assert.That(preview.Problems, Has.Length.EqualTo(1));
		Assert.That(preview.Problems[0].Severity, Is.EqualTo(LogLevel.Warning));
		Assert.That(preview.Problems[0].IsError, Is.False);
		Assert.That(preview.Problems[0].Line, Is.EqualTo(3));
		Assert.That(preview.Problems[0].Column, Is.EqualTo(3));
		Assert.That(preview.Problems[0].Message, Does.Contain("Nonsense").And.Contain("left out"));
		Assert.That(preview.Document, Is.Not.Null);
		Assert.That(preview.Document.Html, Does.Contain("kept").And.Not.Contain("Nonsense"));
	});

	/// <summary>The host's reading and drawing options reach the reader and the renderer, and the page is still drawn for an offline document.</summary>
	[Test]
	public void TheHostsOptionsReachTheReaderAndTheRenderer() => VisualRendererTestHost.Run(async _ => {
		// The safe vocabulary refuses raw HTML, and the footer and the asset address are the host's
		using var editor = new ExposedPageEditor {
			Themes = VisualRendererTestHost.CreateThemes(),
			MarkupOptions = VisualMarkupOptions.Safe,
			RenderOptions = new RenderOptions { DocumentFooter = "<p>Printed by the test</p>", AssetBaseUrl = "https://cdn.invalid/" }
		};
		var preview = await editor.BuildAsync("<Page title=\"A\"><Paragraph>kept</Paragraph><Html><![CDATA[<b>raw</b>]]></Html></Page>");
		Assert.That(preview.Problems, Is.Not.Empty);
		Assert.That(preview.Document.Html, Does.Contain("kept").And.Contain("Printed by the test").And.Not.Contain("cdn.invalid").And.Not.Contain("<b>raw</b>"));

		// The full vocabulary, which is the default, draws the same text whole
		editor.MarkupOptions = null;
		preview = await editor.BuildAsync("<Page title=\"A\"><Paragraph>kept</Paragraph><Html><![CDATA[<b>raw</b>]]></Html></Page>");
		Assert.That(preview.Problems, Is.Empty);
		Assert.That(preview.Document.Html, Does.Contain("<b>raw</b>"));
	});

	/// <summary>
	/// A product's editor finishes the page before it is drawn: it fills in sample data, adds problems of its own after those of the
	/// markup, and may refuse to draw a page.
	/// </summary>
	[Test]
	public void AProductsEditorFinishesThePageAndAddsItsOwnProblems() => VisualRendererTestHost.Run(async _ => {
		// The sample editor replaces a tag in the title and remarks on it
		using var editor = new SampleDataEditor { Themes = VisualRendererTestHost.CreateThemes() };
		var preview = await editor.BuildAsync("<Page title=\"Invoice for {Customer}\">\n\t<Wrong />\n\t<Paragraph>Total</Paragraph>\n</Page>");
		Assert.That(preview.Document.Html, Does.Contain("Invoice for Ada Lovelace").And.Not.Contain("{Customer}"));
		Assert.That(preview.Problems.Select(problem => problem.Message), Has.Exactly(2).Items);
		Assert.That(preview.Problems[0].Line, Is.EqualTo(2));
		Assert.That(preview.Problems[1], Is.EqualTo(new MarkupEditorProblem(LogLevel.Warning, 0, 0, "The preview shows sample data")));

		// It refuses a page it has no sample data for
		preview = await editor.BuildAsync("<Page title=\"Secret\"><Paragraph>x</Paragraph></Page>");
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems, Is.EqualTo(new[] { new MarkupEditorProblem(LogLevel.Error, 1, 1, "This page has no sample data") }));
	});

	/// <summary>A form in a page is drawn as a form once the host gives the editor the preparer of the forms services.</summary>
	[Test]
	public void AFormInAPageIsPreparedWithTheHostsPreparer() => VisualRendererTestHost.Run(async _ => {
		// Without a preparer and without a started framework the page is drawn as it was read
		var markup = """
			<Page title="Enquiries">
				<Form name="enquiry"><Section title="About you"><TextBox id="FirstName" label="First name" /></Section><Submit text="Send" /></Form>
			</Page>
			""";
		using var editor = new ExposedPageEditor { Themes = VisualRendererTestHost.CreateThemes() };
		var preview = await editor.BuildAsync(markup);
		Assert.That(preview.Document, Is.Not.Null);
		Assert.That(preview.Document.Html, Does.Not.Contain("data-ln-form-name"));

		// With the preparer the form is drawn with its field and its script
		using var services = new ServiceCollection().AddFormServices().BuildServiceProvider();
		editor.PagePreparer = services.GetRequiredService<VisualPagePreparer>();
		preview = await editor.BuildAsync(markup);
		Assert.That(preview.Problems, Is.Empty);
		Assert.That(preview.Document.Html, Does.Contain("data-ln-form-name=\"enquiry\"").And.Contain("First name").And.Contain("forms.js"));
	});

	/// <summary>
	/// On screen the editor previews the page in the browser engine, and a text that can no longer be read keeps the page that was drawn
	/// last while its error leads to the place.
	/// </summary>
	[Test]
	public void TheEditorPreviewsThePageAndKeepsItWhileTheTextIsBroken() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The page is drawn when the editor comes on screen
		using var editor = new PageMarkupEditor { Themes = VisualRendererTestHost.CreateThemes(), MarkupText = ContactPage, PreviewDelay = 600000 };
		editor.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(editor.IsPreviewCurrent, Is.True);
		Assert.That(editor.Problems, Is.Empty);
		Assert.That(await editor.View.ExecuteScriptAsync("document.body.innerText"), Does.Contain("Talk to us"));
		using (var picture = await editor.View.CaptureAsync())
			picture.Save(System.IO.Path.Combine(VisualRendererTestHost.OutputFolder, "page-editor-preview.png"));

		// The author breaks the heading's end tag
		editor.MarkupText = ContactPage.Replace("</Heading>", "</Headin>");
		await editor.RefreshPreviewAsync();
		Assert.That(editor.HasErrors, Is.True);
		Assert.That(editor.IsPreviewCurrent, Is.False);
		Assert.That(await editor.View.ExecuteScriptAsync("document.body.innerText"), Does.Contain("Talk to us"));
		editor.GoToProblem(editor.Problems[0]);
		Assert.That(editor.CaretLine, Is.EqualTo(2));

		// A picture of the editor's own parts, for a review of the screen. The engine draws the preview itself, so it is not in this picture.
		using var window = new Bitmap(editor.Width, editor.Height, PixelFormat.Format32bppRgb);
		editor.DrawToBitmap(window, new Rectangle(Point.Empty, editor.Size));
		window.Save(System.IO.Path.Combine(VisualRendererTestHost.OutputFolder, "page-editor-window.png"), ImageFormat.Png);
	});

	#region Inner Types

	/// <summary>A page editor whose build step a test can call, as the editor itself does on a worker thread.</summary>
	private class ExposedPageEditor : PageMarkupEditor {

		/// <summary>Runs the build step for a text.</summary>
		public Task<MarkupEditorPreview> BuildAsync(string text) => BuildPreviewAsync(text, CancellationToken.None);
	}

	/// <summary>A product's editor: it shows a customer's name where the page has its tag, says so, and has no sample data for a page titled Secret.</summary>
	private sealed class SampleDataEditor : ExposedPageEditor {

		/// <summary>Fills in the sample data before the page's blocks are prepared.</summary>
		protected override async Task<PageBase> PreparePageAsync(PageBase page, IList<MarkupEditorProblem> problems, CancellationToken cancellationToken) {
			// A page that is refused keeps the preview that was shown last
			if (page.Title == "Secret") {
				problems.Add(new MarkupEditorProblem(LogLevel.Error, 1, 1, "This page has no sample data"));
				return null;
			}
			problems.Add(new MarkupEditorProblem(LogLevel.Warning, 0, 0, "The preview shows sample data"));
			return await base.PreparePageAsync(page with { Title = page.Title.Replace("{Customer}", "Ada Lovelace") }, problems, cancellationToken);
		}
	}

	#endregion
}
