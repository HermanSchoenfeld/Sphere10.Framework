// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Web.VisualRenderer;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// A window that previews a rendered document as the browser engine prints it. Its tool strip prints through the engine's print dialog,
/// saves the document as a PDF file and zooms the preview. A product calls
/// <see cref="ShowAsync(IWin32Window, string, HtmlRenderResult, IVisualResourceProvider, CancellationToken)"/> with its owner window, a
/// title and what its renderer returned.
/// </summary>
/// <remarks>
/// The window opens at once and the document appears when the engine has loaded it. When the engine is missing, the window says what is
/// missing in place of the document and its commands say why they are disabled. A product that needs a configured or modeless window
/// creates the form, sets <see cref="DocumentTitle"/> and <see cref="Document"/> and shows it.
/// </remarks>
public partial class VisualPrintPreviewForm : FormEx {
	private const string DefaultTitle = "Print Preview";
	private static readonly double[] ZoomLevels = [0.25, 0.33, 0.5, 0.67, 0.75, 0.8, 0.9, 1, 1.1, 1.25, 1.5, 1.75, 2, 2.5, 3, 4, 5];

	/// <summary>Creates a window that previews nothing yet.</summary>
	public VisualPrintPreviewForm() {
		// The icons are drawn for the DPI the window is created at, and the commands start in the state of a window without a document
		InitializeComponent();
		ApplyGlyphs();
		UpdateCommands();
	}

	/// <summary>The view that shows the document, for a host that sets its data folder or its link and resource policy before the window opens.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualRendererView View => _view;

	/// <summary>The name of the document, which the caption shows before the words Print Preview and the suggested PDF file name is made from.</summary>
	[Category("Appearance")]
	[DefaultValue("")]
	public string DocumentTitle {
		get;
		set {
			// The caption follows the title
			field = value ?? string.Empty;
			Text = field.Length == 0 ? DefaultTitle : $"{field} - {DefaultTitle}";
		}
	} = string.Empty;

	/// <summary>
	/// The document the window loads when it opens. Set it before the window is shown. A host that replaces the document of an open
	/// window awaits <see cref="VisualRendererView.ShowAsync(VisualRendererDocument, CancellationToken)"/> on <see cref="View"/>.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public VisualRendererDocument Document { get; set; }

	/// <summary>Whether Save As PDF lays the pages on their side.</summary>
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool LandscapePdf { get; set; }

	/// <summary>Whether the engine has loaded <see cref="Document"/>, so that it can be printed and saved.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool IsDocumentLoaded { get; private set; }

	/// <summary>Shows what a renderer returned in a modal preview window and returns when the user closes it.</summary>
	/// <param name="owner">The window the preview belongs to.</param>
	/// <param name="title">The name of the document, for the caption and the suggested PDF file name.</param>
	/// <param name="result">The page and its assets, rendered with <see cref="RenderEnvironment.Offline"/> and no asset base address.</param>
	/// <param name="resources">Supplies the other files the page refers to by relative address, or null when it refers to none.</param>
	/// <param name="cancellationToken">Closes the window and throws.</param>
	public static Task ShowAsync(IWin32Window owner, string title, HtmlRenderResult result, IVisualResourceProvider resources = null,
		CancellationToken cancellationToken = default)
		=> ShowAsync(owner, title, new VisualRendererDocument(result, resources), cancellationToken);

	/// <summary>Shows a document in a modal preview window and returns when the user closes it.</summary>
	/// <param name="owner">The window the preview belongs to.</param>
	/// <param name="title">The name of the document, for the caption and the suggested PDF file name.</param>
	/// <param name="document">The page with its assets and the host's provider.</param>
	/// <param name="cancellationToken">Closes the window and throws.</param>
	public static async Task ShowAsync(IWin32Window owner, string title, VisualRendererDocument document, CancellationToken cancellationToken = default) {
		// The window lives for the length of the call
		Guard.ArgumentNotNull(document, nameof(document));
		cancellationToken.ThrowIfCancellationRequested();
		using var form = new VisualPrintPreviewForm { DocumentTitle = title, Document = document };
		await form.ShowModalAsync(owner, cancellationToken);
	}

	/// <summary>Shows this window as a modal dialog and returns when the user closes it. The caller keeps the window in a <c>using</c> scope.</summary>
	/// <param name="owner">The window the preview belongs to.</param>
	/// <param name="cancellationToken">Closes and disposes the window, and throws once Windows has given the owner back.</param>
	public async Task ShowModalAsync(IWin32Window owner, CancellationToken cancellationToken = default) {
		// The modal task ends when the user closes the window
		cancellationToken.ThrowIfCancellationRequested();
		var showing = this.ShowDialogAsync(owner);
		try {
			await showing.WaitAsync(cancellationToken);
		} catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
			// Cancellation may precede the posted native show
			Dispose();
			_ = await Tools.Exceptions.ExecuteCapturingExceptionAsync<ObjectDisposedException>(() => showing);
			throw;
		}
	}

	/// <summary>Opens the engine's print dialog for the document.</summary>
	/// <exception cref="InvalidOperationException">No document is shown.</exception>
	/// <exception cref="VisualRendererEngineException">The engine is missing or could not start.</exception>
	public Task PrintAsync() => _view.PrintAsync();

	/// <summary>Asks the user for a file and writes the document to it as PDF. Does nothing when the user cancels.</summary>
	/// <returns>The path of the written file, or null when the user cancelled.</returns>
	/// <exception cref="InvalidOperationException">No document is shown.</exception>
	/// <exception cref="VisualRendererEngineException">The engine is missing, could not start or could not write the file.</exception>
	public async Task<string> SavePdfAsync() {
		// The command cannot be started again while the file is written
		var path = SelectPdfPath();
		if (path == null)
			return null;
		_savePdfButton.Enabled = false;
		using var restore = Tools.Scope.ExecuteOnDispose(UpdateCommands);
		await _view.SavePdfAsync(path, LandscapePdf);
		return path;
	}

	/// <summary>Loads <see cref="Document"/> once the window is on screen, so that the user sees the window open before the engine starts.</summary>
	protected override async void OnShown(EventArgs e) {
		// A design surface and a window without a document load nothing
		base.OnShown(e);
		if (Document == null || DesignMode || Tools.Runtime.IsDesignMode)
			return;

		// A missing engine says so in place of the document, and any other failure is shown to the user. Closing the window ends the wait.
		try {
			await _view.ShowAsync(Document);
			IsDocumentLoaded = true;
		} catch (OperationCanceledException) {
			return;
		} catch (Exception error) {
			if (!IsDisposed && _view.EngineState != VisualRendererEngineState.Unavailable)
				await DialogEx.ShowAsync(this, SystemIconType.Error, DefaultTitle, error.ToUserMessage(), "OK");
		}
		if (!IsDisposed)
			UpdateCommands();
	}

	/// <summary>Draws the command icons again for the DPI of the display the window moved to.</summary>
	protected override void OnDpiChangedAfterParent(EventArgs e) {
		// WinForms keeps tool strip images at the size they were created for
		base.OnDpiChangedAfterParent(e);
		ApplyGlyphs();
	}

	/// <summary>Asks the user where to save the PDF. A derived window replaces the question while keeping the saving itself.</summary>
	/// <returns>The chosen path, or null when the user cancelled.</returns>
	protected virtual string SelectPdfPath() {
		// The suggested name is the document's title without the characters a file name cannot hold
		var name = new string(DocumentTitle.Where(character => !Path.GetInvalidFileNameChars().Contains(character)).ToArray()).Trim();
		using var picker = new SaveFileDialog {
			Title = "Save As PDF",
			FileName = (name.Length == 0 ? "Document" : name) + ".pdf",
			Filter = "PDF Document (*.pdf)|*.pdf",
			DefaultExt = "pdf",
			AddExtension = true,
			OverwritePrompt = true,
			CheckPathExists = true,
			RestoreDirectory = true
		};
		return picker.ShowDialog(this) == DialogResult.OK ? picker.FileName : null;
	}

	// Draws the command icons at the tool strip's logical 16 pixels for the current DPI.
	private void ApplyGlyphs() {
		// The tool strip is told the size, or it would scale the images back to 16 pixels
		var size = LogicalToDeviceUnits(16);
		_toolStrip.ImageScalingSize = new Size(size, size);
		ToolStripGlyphs.Apply(_printButton, ToolStripGlyphs.Print, size);
		ToolStripGlyphs.Apply(_savePdfButton, ToolStripGlyphs.Save, size);
		ToolStripGlyphs.Apply(_zoomOutButton, ToolStripGlyphs.ZoomOut, size);
		ToolStripGlyphs.Apply(_zoomInButton, ToolStripGlyphs.ZoomIn, size);
		ToolStripGlyphs.Apply(_actualSizeButton, ToolStripGlyphs.ActualSize, size);
	}

	// Releases the icons, which the window drew and owns. The designer's Dispose calls it.
	private void ReleaseGlyphs() {
		// A tool strip item does not dispose its image
		foreach (ToolStripItem item in _toolStrip.Items)
			item.ReplaceImage(null);
	}

	// Enables the commands that can run now, and has every other command say in its tool tip what it waits for.
	private void UpdateCommands() {
		// Printing and saving need a loaded document, and so does zooming, which acts on the engine
		var waitingFor = _view.EngineState == VisualRendererEngineState.Unavailable
			? "Not available, because the browser engine is not available"
			: IsDocumentLoaded ? null : "Not available until the document has loaded";
		_printButton.Enabled = _savePdfButton.Enabled = _zoomOutButton.Enabled = _zoomInButton.Enabled = _actualSizeButton.Enabled = waitingFor == null;
		_printButton.ToolTipText = waitingFor ?? "Choose a printer and print the document";
		_savePdfButton.ToolTipText = waitingFor ?? "Save the document as a PDF file";
		_zoomOutButton.ToolTipText = waitingFor ?? "Make the preview smaller";
		_zoomInButton.ToolTipText = waitingFor ?? "Make the preview larger";
		_actualSizeButton.ToolTipText = waitingFor ?? "Show the preview at its actual size";
		_zoomLabel.Text = _view.ZoomFactor.ToString("P0");
	}

	// Runs a command of the tool strip and shows its failure to the user. Closing the window while it runs ends it silently.
	private async Task RunCommandAsync(Func<Task> command) {
		// The failure never reaches the message loop
		try {
			await command();
		} catch (OperationCanceledException) {
			return;
		} catch (Exception error) {
			if (!IsDisposed)
				await DialogEx.ShowAsync(this, SystemIconType.Error, DefaultTitle, error.ToUserMessage(), "OK");
		}
	}

	// Moves the preview to the next zoom level below or above the current one.
	private void StepZoom(bool larger) {
		// The user may have zoomed in the page to a level between two steps
		var current = _view.ZoomFactor;
		var next = larger
			? ZoomLevels.Where(level => level > current + 0.001).DefaultIfEmpty(ZoomLevels[^1]).First()
			: ZoomLevels.Where(level => level < current - 0.001).DefaultIfEmpty(ZoomLevels[0]).Last();
		_view.ZoomFactor = next;
	}

	// The Print command.
	private async void PrintButtonClick(object sender, EventArgs e) => await RunCommandAsync(PrintAsync);

	// The Save As PDF command.
	private async void SavePdfButtonClick(object sender, EventArgs e) => await RunCommandAsync(SavePdfAsync);

	// The Zoom Out command.
	private void ZoomOutButtonClick(object sender, EventArgs e) => StepZoom(false);

	// The Zoom In command.
	private void ZoomInButtonClick(object sender, EventArgs e) => StepZoom(true);

	// The Actual Size command.
	private void ActualSizeButtonClick(object sender, EventArgs e) => _view.ZoomFactor = 1;

	// The commands follow the engine, which may be missing or stop.
	private void ViewEngineStateChanged() => UpdateCommands();

	// The zoom label follows the view, where the user may zoom with the mouse wheel.
	private void ViewZoomFactorChanged() => UpdateCommands();
}
