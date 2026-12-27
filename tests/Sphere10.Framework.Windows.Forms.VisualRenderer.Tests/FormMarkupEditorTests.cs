// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The form editor's build step, which inspects a form, lists its problems at their lines and columns and draws a form without errors
/// with the forms runtime, and the steps a product overrides to preview with its own values and layout. The step is checked without the
/// browser engine, and one test fills the previewed form in through it.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class FormMarkupEditorTests {
	private const string EnquiryForm = """
		<Form name="services-enquiry" title="Services Enquiry">
			<Section title="About you">
				<TextBox id="FirstName" label="First name" required="true" />
			</Section>
			<Submit text="Submit" message="Thank you." />
		</Form>
		""";

	private ServiceProvider _services;

	/// <summary>Registers the forms services as a host does, without a started framework.</summary>
	[SetUp]
	public void RegisterFormServices() => _services = new ServiceCollection().AddFormServices().BuildServiceProvider();

	/// <summary>Releases the services.</summary>
	[TearDown]
	public void ReleaseFormServices() => _services.Dispose();

	/// <summary>A form without problems is drawn as a form that cannot be sent, with the forms runtime among the document's files.</summary>
	[Test]
	public void AGoodFormIsDrawnWithTheFormsRuntime() => VisualRendererTestHost.Run(async _ => {
		// The step inspects, prepares and draws
		using var editor = new ExposedFormEditor { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };
		var preview = await editor.BuildAsync(EnquiryForm);
		Assert.That(preview.Problems, Is.Empty);
		Assert.That(preview.Document, Is.Not.Null);

		// The form has its field, no address to send to and the mark of a preview, and its script is served from the document's memory
		var html = preview.Document.Html;
		Assert.That(html, Does.Contain("data-ln-form-name=\"services-enquiry\"").And.Contain("First name"));
		Assert.That(html, Does.Contain("data-ln-form-preview").And.Contain("action=\"\""));
		Assert.That(html, Does.Contain("<title>Services Enquiry</title>"));
		var script = preview.Document.Assets.Single(asset => asset.RelativePath.EndsWith("/forms/forms.js"));
		Assert.That(html, Does.Contain(script.RelativePath));
		Assert.That(preview.Document.GetResponse("GET", VisualRendererDocument.BaseUrl + script.RelativePath).IsSuccess, Is.True);
	});

	/// <summary>A form written as JSON is drawn like the same form in markup, and JSON that cannot be read is an error where its reader stopped.</summary>
	[Test]
	public void AFormWrittenAsJsonIsDrawn() => VisualRendererTestHost.Run(async _ => {
		// The forms library writes the JSON of the form the markup holds
		using var editor = new ExposedFormEditor { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };
		var json = FormMarkup.WriteJson(FormInspector.Inspect(EnquiryForm).Form);
		var preview = await editor.BuildAsync(json);
		Assert.That(preview.Problems, Is.Empty);
		Assert.That(preview.Document.Html, Does.Contain("data-ln-form-name=\"services-enquiry\"").And.Contain("First name"));

		// The second line holds something that is no JSON
		preview = await editor.BuildAsync("{\n\t\"name\": oops\n}");
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems.Select(problem => (problem.Severity, problem.Line)), Is.EqualTo(new[] { (LogLevel.Error, 2) }));
	});

	/// <summary>A form with an error is not drawn, and the error stands at the line and column of the block it concerns.</summary>
	[Test]
	public void AFormWithAnErrorIsNotDrawn() => VisualRendererTestHost.Run(async _ => {
		// Two fields share an id, of which the second is on the fourth line
		using var editor = new ExposedFormEditor { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };
		var preview = await editor.BuildAsync(
			"<Form name=\"f\">\n\t<Section title=\"S\">\n\t\t<TextBox id=\"A\" label=\"First\" />\n\t\t<TextBox id=\"A\" label=\"Second\" />\n\t</Section>\n</Form>"
		);
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems, Has.Length.EqualTo(1));
		Assert.That(preview.Problems[0].Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(preview.Problems[0].Line, Is.EqualTo(4));
		Assert.That(preview.Problems[0].Column, Is.GreaterThan(0));
		Assert.That(preview.Problems[0].Message, Is.EqualTo("The id 'A' is used by 2 blocks"));
	});

	/// <summary>Markup that cannot be read gives one error where its reader stopped, and text that holds no form gives one error without a place.</summary>
	[Test]
	public void TextThatHoldsNoFormGivesAnError() => VisualRendererTestHost.Run(async _ => {
		// The text box is never closed
		using var editor = new ExposedFormEditor { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };
		var preview = await editor.BuildAsync("<Form name=\"f\">\n\t<TextBox id=\"A\" label=\"A\">\n</Form>");
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems.Select(problem => (problem.Severity, problem.Line, problem.Column)), Is.EqualTo(new[] { (LogLevel.Error, 3, 3) }));

		// Nothing was typed yet
		preview = await editor.BuildAsync(string.Empty);
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems, Is.EqualTo(new[] { new MarkupEditorProblem(LogLevel.Error, 0, 0, "The text holds no form") }));

		// The markup is a page
		preview = await editor.BuildAsync("<Page title=\"x\" />");
		Assert.That(preview.Document, Is.Null);
		Assert.That(preview.Problems.Select(problem => (problem.Severity, problem.Line, problem.Column)), Is.EqualTo(new[] { (LogLevel.Error, 1, 1) }));
	});

	/// <summary>A part the reader leaves out is a warning at its place, and the form is drawn without it.</summary>
	[Test]
	public void APartThatIsLeftOutIsAWarningAndTheFormIsDrawn() => VisualRendererTestHost.Run(async _ => {
		// The fifth line holds an element the vocabulary does not know
		using var editor = new ExposedFormEditor { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };
		var preview = await editor.BuildAsync(EnquiryForm.Replace("<Submit", "<Wibble />\n\t<Submit"));
		Assert.That(preview.Problems, Has.Length.EqualTo(1));
		Assert.That(preview.Problems[0].Severity, Is.EqualTo(LogLevel.Warning));
		Assert.That(preview.Problems[0].Line, Is.EqualTo(5));
		Assert.That(preview.Problems[0].Message, Does.Contain("Wibble"));
		Assert.That(preview.Document, Is.Not.Null);
		Assert.That(preview.Document.Html, Does.Contain("First name"));
	});

	/// <summary>
	/// Without a preparer, and without a started framework to ask for one, a form cannot be drawn, which the editor lists as an error that
	/// names the registration a host is missing.
	/// </summary>
	[Test]
	public void WithoutAPreparerTheEditorNamesTheMissingRegistration() => VisualRendererTestHost.Run(async owner => {
		// The refresh itself does not fail
		using var editor = new FormMarkupEditor { Themes = VisualRendererTestHost.CreateThemes(), MarkupText = EnquiryForm };
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		await editor.RefreshPreviewAsync();
		Assert.That(editor.Problems, Has.Length.EqualTo(1));
		Assert.That(editor.Problems[0].Severity, Is.EqualTo(LogLevel.Error));
		Assert.That(editor.Problems[0].Message, Does.StartWith("The preview could not be built.").And.Contain("AddFormServices"));
		Assert.That(editor.IsPreviewCurrent, Is.False);
	});

	/// <summary>A product's editor previews the form with its own values and inside its own page.</summary>
	[Test]
	public void AProductsEditorPreviewsWithItsOwnValuesAndPage() => VisualRendererTestHost.Run(async _ => {
		// The sample editor fills in a first name and draws the form beneath a heading of its own
		using var editor = new SampleValuesEditor { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };
		var preview = await editor.BuildAsync(EnquiryForm);
		Assert.That(preview.Problems, Is.Empty);
		Assert.That(preview.Document.Html, Does.Contain("value=\"Ada\"").And.Contain("Sample of services-enquiry").And.Contain("<title>Sample layout</title>"));
	});

	/// <summary>
	/// On screen the previewed form is a working form: the forms runtime checks what is entered, and sending a valid form goes nowhere.
	/// </summary>
	[Test]
	public void ThePreviewedFormChecksItsFieldsAndIsSentNowhere() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The form is drawn when the editor comes on screen
		using var editor = new FormMarkupEditor {
			Themes = VisualRendererTestHost.CreateThemes(),
			Preparer = _services.GetRequiredService<FormPreparer>(),
			MarkupText = EnquiryForm,
			PreviewDelay = 600000
		};
		editor.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		await VisualRendererTestHost.PlaceEditorAsync(owner, editor);
		Assert.That(editor.Problems, Is.Empty);
		Assert.That(editor.IsPreviewCurrent, Is.True);
		Assert.That(await editor.View.ExecuteScriptAsync("document.querySelectorAll('form').length"), Is.EqualTo("1"));
		using (var picture = await editor.View.CaptureAsync())
			picture.Save(System.IO.Path.Combine(VisualRendererTestHost.OutputFolder, "form-editor-preview.png"));

		// Sending the form without its required first name is refused by the runtime, which marks the form
		await editor.View.ExecuteScriptAsync("document.querySelector('form').requestSubmit()");
		Assert.That(
			await editor.View.ExecuteScriptAsync("document.querySelector('[data-ln-form-state]')?.getAttribute('data-ln-form-state') ?? null"),
			Is.EqualTo("\"error\"")
		);

		// Sending it filled in posts nothing, and the document stays
		await editor.View.ExecuteScriptAsync("document.querySelector('input[name=FirstName]').value = 'Ada'; document.querySelector('form').requestSubmit()");
		await Task.Delay(500);
		Assert.That(await editor.View.ExecuteScriptAsync("location.href"), Is.EqualTo($"\"{VisualRendererDocument.Url}\""));
		Assert.That(await editor.View.ExecuteScriptAsync("document.querySelectorAll('form').length"), Is.EqualTo("1"));
		Assert.That(
			await editor.View.ExecuteScriptAsync("document.querySelector('[data-ln-form-state]')?.getAttribute('data-ln-form-state') ?? null"),
			Is.Not.EqualTo("\"submitting\"")
		);
	});

	#region Inner Types

	/// <summary>A form editor whose build step a test can call, as the editor itself does on a worker thread.</summary>
	private class ExposedFormEditor : FormMarkupEditor {

		/// <summary>Runs the build step for a text.</summary>
		public Task<MarkupEditorPreview> BuildAsync(string text) => BuildPreviewAsync(text, CancellationToken.None);
	}

	/// <summary>A product's editor: it previews the form filled in with a sample first name, beneath a heading on a page of the product's own.</summary>
	private sealed class SampleValuesEditor : ExposedFormEditor {

		/// <summary>The sample values.</summary>
		protected override FormBindContext CreateBindContext(Form form) => new() { Values = new FormValues { ["FirstName"] = "Ada" } };

		/// <summary>The product's page around the form.</summary>
		protected override PageBase CreatePage(Form form, FormView view)
			=> new Page { Title = "Sample layout", ShowTitle = false, Children = [new Html { Markup = $"<h2>Sample of {form.Name}</h2>" }, view] };
	}

	#endregion
}
