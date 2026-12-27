// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Sphere10.Framework.Data.Forms;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The control that shows a form with the values someone entered: drawn as answers to read by default, or as a form to change, and
/// refused in words when the form's text cannot be read. The drawing is checked without the browser engine, and one test shows it.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class FormValuesViewTests {
	private const string ToolboxTalk = """
		<Form name="toolbox-talk" title="Toolbox Talk">
			<Section title="Talk">
				<TextBox id="Topic" label="Topic" required="true" />
				<RadioList id="Weather" label="Weather">
					<Option value="dry">Dry and clear</Option>
					<Option value="wet">Wet underfoot</Option>
				</RadioList>
				<TextBox id="Notes" label="Notes" />
			</Section>
			<Submit text="Submit" />
		</Form>
		""";

	private const string SignOff = """
		<Form name="sign-off" title="Sign-Off">
			<Section title="Customer">
				<TextBox id="Name" label="Name" />
				<SignatureBox id="Signature" label="Signature" />
			</Section>
			<Submit text="Submit" />
		</Form>
		""";

	private ServiceProvider _services;

	/// <summary>Registers the forms services as a host does, without a started framework.</summary>
	[SetUp]
	public void RegisterFormServices() => _services = new ServiceCollection().AddFormServices().BuildServiceProvider();

	/// <summary>Releases the services.</summary>
	[TearDown]
	public void ReleaseFormServices() => _services.Dispose();

	/// <summary>The values are drawn as answers: a choice shows the text of its option, and nothing can be typed or sent.</summary>
	[Test]
	public void AFilledFormIsDrawnAsAnswers() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var document = await view.RenderAsync(ToolboxTalk, new FormValues { ["Topic"] = "Working at heights", ["Weather"] = "wet" });

		var html = document.Html;
		Assert.That(html, Does.Contain("<title>Toolbox Talk</title>"));
		Assert.That(html, Does.Contain("Topic").And.Contain("Working at heights"));
		Assert.That(html, Does.Contain("Wet underfoot").And.Not.Contain("Dry and clear"));
		Assert.That(html, Does.Not.Contain("<input").And.Not.Contain("<form"));
		Assert.That(view.View.EngineState, Is.EqualTo(VisualRendererEngineState.NotStarted), "Drawing a document asks for no browser engine.");
	});

	/// <summary>Asked to, the control draws the form to change, holding the values.</summary>
	[Test]
	public void TheFormIsDrawnForChangingWhenAsked() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var document = await view.RenderAsync(ToolboxTalk, new FormValues { ["Topic"] = "Working at heights" }, FormMode.Edit);
		Assert.That(document.Html, Does.Contain("<input").And.Contain("value=\"Working at heights\""));
	});

	/// <summary>A text that cannot be read as a form is refused with its problems, each at its place.</summary>
	[Test]
	public void ATextThatIsNoFormIsRefusedWithItsProblems() => VisualRendererTestHost.Run(_ => {
		using var view = CreateView();
		Assert.That(
			async () => await view.RenderAsync(
				"<Form name=\"f\">\n\t<Section title=\"S\">\n\t\t<TextBox id=\"A\" label=\"First\" />\n\t\t<TextBox id=\"A\" label=\"Second\" />\n\t</Section>\n</Form>",
				new FormValues()
			),
			Throws.InvalidOperationException.With.Message.Contains("Line 4").And.Message.Contains("The id 'A' is used by 2 blocks")
		);
		return System.Threading.Tasks.Task.CompletedTask;
	});

	/// <summary>
	/// Told the files of the submission and where a stored file is served, the control draws a stored signature as its drawing, which the
	/// document then serves from the files given with it. Told neither, it draws the signature as words alone.
	/// </summary>
	[Test]
	public void AStoredSignatureIsDrawnFromTheFilesTheHostNames() => VisualRendererTestHost.Run(async _ => {
		using var view = CreateView();
		var key = Guid.Parse("5b0f3f0e-3d0a-4c38-9b55-0d6a1c1f7a11");
		var values = new FormValues { ["Name"] = "Jordan Blake", ["Signature"] = key.ToString() };
		var drawing = new byte[] { 137, 80, 78, 71 };
		var options = new FormViewOptions {
			FileUrl = "files/{Value}.png",
			Files = [new FormSubmissionFile { Field = "Signature", Key = key, FileName = SignatureBox.FileName, ContentType = SignatureBox.ContentType, Length = drawing.Length, SignedUtc = new DateTime(2026, 12, 25, 4, 47, 12, DateTimeKind.Utc) }]
		};

		// Without the files the signature is words
		var words = await view.RenderAsync(SignOff, values);
		Assert.That(words.Html, Does.Contain("Jordan Blake").And.Contain("Signed").And.Not.Contain($"files/{key}.png"));
		Assert.That(words.Resources, Is.Null);

		// With them it is the drawing and the moment it was signed, and the document serves the drawing
		var drawn = await view.RenderAsync(SignOff, values, FormMode.View, options, new Files($"files/{key}.png", drawing));
		Assert.That(drawn.Html, Does.Contain($"<img").And.Contain($"files/{key}.png").And.Contain("25 Dec 2026 04:47:12 UTC"));
		Assert.That(drawn.Resources.TryGetResource($"files/{key}.png", out var served), Is.True);
		Assert.That(served.ToArray(), Is.EqualTo(drawing));
	});

	/// <summary>The files given with one form are that form's alone: the control's own resources serve whatever a form is given no files for.</summary>
	[Test]
	public void FilesGivenWithAFormDoNotReplaceTheControlsResources() => VisualRendererTestHost.Run(async owner => {
		using var view = CreateView();
		view.Resources = new Files("images/logo.png", [1, 2, 3]);
		var own = await view.RenderAsync(SignOff, new FormValues(), FormMode.View, new FormViewOptions(), new Files("files/a.png", [4]));
		Assert.That(own.Resources.TryGetResource("files/a.png", out _), Is.True);
		Assert.That(own.Resources.TryGetResource("images/logo.png", out _), Is.True, "What the form's files do not have is asked of the control's resources.");
		var shared = await view.RenderAsync(SignOff, new FormValues(), FormMode.View, new FormViewOptions());
		Assert.That(shared.Resources.TryGetResource("images/logo.png", out _), Is.True);
		Assert.That(shared.Resources.TryGetResource("files/a.png", out _), Is.False);
	});

	/// <summary>The control shows the drawn answers in its view.</summary>
	[Test]
	public void AFilledFormIsShown() => VisualRendererTestHost.RunWithEngine(async owner => {
		using var view = CreateView();
		view.Dock = System.Windows.Forms.DockStyle.Fill;
		view.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		owner.Controls.Add(view);
		await view.ShowAsync(ToolboxTalk, new FormValues { ["Topic"] = "Working at heights", ["Weather"] = "dry" });

		var text = await view.View.ExecuteScriptAsync("document.body.innerText");
		Assert.That(text, Does.Contain("Working at heights").And.Contain("Dry and clear"));
	});

	private FormValuesView CreateView() => new() { Themes = VisualRendererTestHost.CreateThemes(), Preparer = _services.GetRequiredService<FormPreparer>() };

	// One file at one address.
	private sealed class Files(string path, byte[] content) : IVisualResourceProvider {
		public bool TryGetResource(string relativePath, out ReadOnlyMemory<byte> served) {
			served = string.Equals(relativePath, path, StringComparison.OrdinalIgnoreCase) ? content : default;
			return !served.IsEmpty;
		}
	}
}
