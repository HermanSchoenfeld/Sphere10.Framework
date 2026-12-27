// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using NUnit.Framework;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer.Tests;

/// <summary>
/// The print preview window, shown as a modal dialog off the desktop: its caption, what its commands say before and after the document
/// has loaded, saving as PDF, zooming, and how it ends. Printing itself opens the engine's dialog and is not exercised here.
/// </summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class VisualPrintPreviewFormTests {
	private static readonly string[] Commands = ["_printButton", "_savePdfButton", "_zoomOutButton", "_zoomInButton", "_actualSizeButton"];

	/// <summary>The caption names the document before the words Print Preview, and a window without a document title says Print Preview alone.</summary>
	[TestCase("Run Sheet", "Run Sheet - Print Preview")]
	[TestCase("", "Print Preview")]
	[TestCase(null, "Print Preview")]
	public void TheCaptionNamesTheDocument(string title, string caption) {
		// The caption follows the title without the window being shown
		using var form = new VisualPrintPreviewForm { DocumentTitle = title };
		Assert.That(form.Text, Is.EqualTo(caption));
		Assert.That(form.DocumentTitle, Is.EqualTo(title ?? string.Empty));
	}

	/// <summary>Before the document has loaded every command is disabled and says what it waits for.</summary>
	[Test]
	public void TheCommandsWaitForTheDocument() {
		// A window that was never shown has loaded nothing
		using var form = new VisualPrintPreviewForm();
		var items = form.Controls.OfType<ToolStrip>().Single().Items;
		Assert.That(form.IsDocumentLoaded, Is.False);
		foreach (var name in Commands) {
			Assert.That(items[name].Enabled, Is.False, name);
			Assert.That(items[name].ToolTipText, Is.EqualTo("Not available until the document has loaded"), name);
			Assert.That(items[name].Image, Is.Not.Null, name);
		}
	}

	/// <summary>The entry point a product calls refuses a missing document, and opens no window for a call that is already cancelled.</summary>
	[Test]
	public void TheEntryPointChecksItsArguments() => VisualRendererTestHost.Run(async owner => {
		// Neither call gets as far as a window
		using var cancelled = new CancellationTokenSource();
		cancelled.Cancel();
		var document = new VisualRendererDocument("<p>page</p>");
		await Assert.ThatAsync(() => VisualPrintPreviewForm.ShowAsync(owner, "Title", (VisualRendererDocument)null), Throws.ArgumentNullException);
		await Assert.ThatAsync(() => VisualPrintPreviewForm.ShowAsync(owner, "Title", document, cancelled.Token), Throws.InstanceOf<OperationCanceledException>());
		Assert.That(System.Windows.Forms.Application.OpenForms.Cast<Form>(), Is.EqualTo(new[] { owner }));
	});

	/// <summary>
	/// The window loads its document once it is shown. Its commands are then available, Save As PDF writes the file the user chose and
	/// does nothing when the user cancels, the zoom commands step the magnification, and closing the window ends the call.
	/// </summary>
	[Test]
	public void ShowsTheDocumentSavesItAsPdfAndZooms() => VisualRendererTestHost.RunWithEngine(async owner => {
		// The window is shown as a dialog of the owner
		using var form = new SamplePreviewForm {
			DocumentTitle = "Run Sheet",
			Document = new VisualRendererDocument("<!DOCTYPE html><html><head><title>Run Sheet</title></head><body><h1>Run Sheet</h1><p>Three items</p></body></html>")
		};
		form.View.UserDataFolder = VisualRendererTestHost.UserDataFolder;
		var showing = form.ShowModalAsync(owner);
		await VisualRendererTestHost.WaitUntilAsync(() => form.IsDocumentLoaded, "the window loaded its document");
		Assert.That(await form.View.ExecuteScriptAsync("document.querySelector('h1').innerText"), Is.EqualTo("\"Run Sheet\""));

		// Every command is available and says what it does
		var items = form.Controls.OfType<ToolStrip>().Single().Items;
		foreach (var name in Commands) {
			Assert.That(items[name].Enabled, Is.True, name);
			Assert.That(items[name].ToolTipText, Does.Not.Contain("Not available"), name);
		}

		// A user who cancels the file dialog saves nothing, and one who chooses a file gets a PDF there
		Assert.That(await form.SavePdfAsync(), Is.Null);
		var path = Path.Combine(VisualRendererTestHost.OutputFolder, "preview-window.pdf");
		form.Choose(path);
		Assert.That(await form.SavePdfAsync(), Is.EqualTo(path));
		Assert.That(Encoding.Latin1.GetString(File.ReadAllBytes(path)), Does.StartWith("%PDF"));
		Assert.That(items["_savePdfButton"].Enabled, Is.True);

		// The zoom commands step through fixed levels, and the label between them shows the level
		items["_zoomInButton"].PerformClick();
		Assert.That(form.View.ZoomFactor, Is.EqualTo(1.1).Within(0.001));
		Assert.That(items["_zoomLabel"].Text, Is.EqualTo(1.1.ToString("P0")));
		items["_zoomOutButton"].PerformClick();
		items["_zoomOutButton"].PerformClick();
		Assert.That(form.View.ZoomFactor, Is.EqualTo(0.9).Within(0.001));
		items["_actualSizeButton"].PerformClick();
		Assert.That(form.View.ZoomFactor, Is.EqualTo(1).Within(0.001));
		Assert.That(items["_zoomLabel"].Text, Is.EqualTo(1.0.ToString("P0")));

		// Pictures of the window and of the page in it, for a review of the screen
		using (var window = new Bitmap(form.Width, form.Height, PixelFormat.Format32bppRgb)) {
			form.DrawToBitmap(window, new Rectangle(Point.Empty, form.Size));
			window.Save(Path.Combine(VisualRendererTestHost.OutputFolder, "preview-window.png"), ImageFormat.Png);
		}
		using (var page = await form.View.CaptureAsync())
			page.Save(Path.Combine(VisualRendererTestHost.OutputFolder, "preview-window-page.png"), ImageFormat.Png);

		// Closing the window ends the call
		Assert.That(showing.IsCompleted, Is.False);
		form.Close();
		await showing;
	});

	/// <summary>A cancelled call closes and disposes the window, and fails as cancelled.</summary>
	[Test]
	public void CancellationClosesTheWindow() => VisualRendererTestHost.Run(async owner => {
		// A window without a document starts no engine
		using var cancellation = new CancellationTokenSource();
		var form = new SamplePreviewForm();
		var showing = form.ShowModalAsync(owner, cancellation.Token);
		await VisualRendererTestHost.WaitUntilAsync(() => form.Visible, "the window opened");
		cancellation.Cancel();
		await Assert.ThatAsync(() => showing, Throws.InstanceOf<OperationCanceledException>());
		Assert.That(form.IsDisposed, Is.True);
		Assert.That(System.Windows.Forms.Application.OpenForms.Cast<Form>(), Is.EqualTo(new[] { owner }));
	});

	/// <summary>
	/// When the engine cannot start, the window says what is missing in place of the document, shows no error dialog and has every
	/// command say why it is disabled. Here the engine's data folder names no full path.
	/// </summary>
	[Test]
	public void AMissingEngineIsShownInPlaceOfTheDocument() => VisualRendererTestHost.Run(async owner => {
		// The window opens and its view fails to start the engine
		using var form = new SamplePreviewForm { DocumentTitle = "Run Sheet", Document = new VisualRendererDocument("<p>never shown</p>") };
		form.View.UserDataFolder = @"relative\folder";
		var showing = form.ShowModalAsync(owner);
		await VisualRendererTestHost.WaitUntilAsync(() => form.View.EngineState == VisualRendererEngineState.Unavailable, "the view said that the engine is missing");
		await Task.Delay(200);

		// No dialog opened over the window, and the commands name the reason
		Assert.That(System.Windows.Forms.Application.OpenForms.Cast<Form>(), Is.EqualTo(new Form[] { owner, form }));
		Assert.That(form.IsDocumentLoaded, Is.False);
		var items = form.Controls.OfType<ToolStrip>().Single().Items;
		foreach (var name in Commands) {
			Assert.That(items[name].Enabled, Is.False, name);
			Assert.That(items[name].ToolTipText, Is.EqualTo("Not available, because the browser engine is not available"), name);
		}
		form.Close();
		await showing;
	});

	#region Inner Types

	/// <summary>
	/// The preview window as a test shows it: off the desktop, without taking the keyboard from the desktop's user, and with the path
	/// the test chose where the real window asks the user for a file.
	/// </summary>
	private sealed class SamplePreviewForm : VisualPrintPreviewForm {
		private string _chosenPath;

		/// <summary>Creates the window at the place off the desktop.</summary>
		public SamplePreviewForm() {
			// A dialog centred on its owner would be moved back onto a display
			StartPosition = FormStartPosition.Manual;
			Location = VisualRendererTestHost.OffScreen;
		}

		/// <summary>The window is shown without being activated.</summary>
		protected override bool ShowWithoutActivation => true;

		/// <summary>Chooses the file the next Save As PDF writes, as the user does in the file dialog. Null cancels.</summary>
		public void Choose(string path) => _chosenPath = path;

		/// <summary>Answers with the chosen path and shows no dialog.</summary>
		protected override string SelectPdfPath() => _chosenPath;
	}

	#endregion
}
