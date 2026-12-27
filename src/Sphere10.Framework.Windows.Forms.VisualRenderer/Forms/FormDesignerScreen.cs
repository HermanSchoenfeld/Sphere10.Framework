// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// An application screen that designs one form in a <see cref="FormDesignerView"/>: its name and description above, and beneath them
/// its text, as form markup or JSON, beside a live preview of the form the text draws and the list of the text's problems. The form is
/// kept by an <see cref="IFormDesignStore"/> the product supplies, and the text is edited in a <see cref="FormMarkupEditor"/>, which a
/// product may replace with one that inspects as its store does.
/// </summary>
/// <remarks>
/// <para>
/// Save stores the form through the store, whose refusal says every reason. Revert drops the changes. Insert puts one of the editor's
/// snippets at the caret, each listed with its symbol, Undo and Redo work on the text, and Print Preview shows the form as it is
/// drawn. The caption is the form's name, followed by an asterisk while the screen holds something that is not saved. The commands
/// are on the screen's tool bar and in the application's menus.
/// </para>
/// <para>
/// Before the host closes a designer in which something was typed, it asks whether to save or discard the changes. Each form has a
/// screen of its own, so that two forms can be compared side by side. A product that opens designers from a list of its forms looks
/// among the host's screens for the designer of a stored form by <see cref="Design"/> before it opens another. A product that
/// wants its list and the designer on one screen hosts a <see cref="FormDesignerView"/> under the list instead.
/// </para>
/// </remarks>
public partial class FormDesignerScreen : ApplicationScreen {
	private readonly FormDesignerView _designer;
	// Every image the screen drew. A menu that mirrors a command borrows its image, so none is released before the screen is
	private readonly List<Image> _drawnImages = [];

	/// <summary>Creates the designer of an empty form without a store, as a design surface shows it.</summary>
	public FormDesignerScreen() : this(new FormDesign(string.Empty, string.Empty, string.Empty), null) {
	}

	/// <summary>Creates the designer of a form, which edits the text in a <see cref="FormMarkupEditor"/> as the Framework provides it.</summary>
	/// <param name="design">A stored design as it was read, or a new design that Save then creates.</param>
	/// <param name="store">Keeps the design. Without one the designer shows and edits the design and cannot save it.</param>
	public FormDesignerScreen(FormDesign design, IFormDesignStore store) : this(design, store, new FormMarkupEditor()) {
	}

	/// <summary>Creates the designer of a form with an editor of the product's own.</summary>
	/// <param name="design">A stored design as it was read, or a new design that Save then creates.</param>
	/// <param name="store">Keeps the design. Without one the designer shows and edits the design and cannot save it.</param>
	/// <param name="editor">
	/// Edits the text, set up with the product's snippets, themes and preparer. The screen takes it as its own, hides its tool strip,
	/// since the screen's tool bar has the commands, and disposes it.
	/// </param>
	public FormDesignerScreen(FormDesign design, IFormDesignStore store, FormMarkupEditor editor) {
		// The view fills the screen under the tool bar, and the editor's commands are the screen's
		Guard.ArgumentNotNull(design, nameof(design));
		Guard.ArgumentNotNull(editor, nameof(editor));
		InitializeComponent();
		editor.ShowToolStrip = false;
		_designer = new FormDesignerView(editor) { Name = "_designer", Dock = DockStyle.Fill, Store = store };
		_designerPanel.Controls.Add(_designer);

		// Every command of the tool bar is offered from the application's menus as well
		ActivationMode = Sphere10.Framework.Application.UI.ScreenActivationMode.MultiInstance;
		UseCommandMenus();
		foreach (var snippet in editor.Snippets) {
			var item = _insertButton.DropDownItems.Add(snippet.Name.Replace("&", "&&"));
			item.Tag = snippet;
			item.Click += InsertItem_Click;
		}
		ApplyCommandImages();

		// The caption and the commands follow what is typed and what the editor finds
		_designer.DesignChanged += ShowState;
		_designer.ShowDesign(design);
		StatusText = design.IsStored ? string.Empty : "Not saved yet";
	}

	/// <summary>The design as it was last saved or read, or as it was given while it is not stored yet. It does not hold what is being typed.</summary>
	[Browsable(false)]
	public FormDesign Design => _designer.Design;

	/// <summary>The editor of the form's text.</summary>
	[Browsable(false)]
	public FormMarkupEditor Editor => _designer.Editor;

	/// <summary>Whether the screen holds something that is not saved: a design that is not stored yet, or a name, description or text that was changed.</summary>
	[Browsable(false)]
	public bool HasChanges => _designer.HasChanges;

	/// <summary>The most characters the Name box takes, which a product sets to what its store keeps.</summary>
	[Category("Behavior"), DefaultValue(32767), Description("The most characters the Name box takes")]
	public int NameMaxLength {
		get => _designer.NameMaxLength;
		set => _designer.NameMaxLength = value;
	}

	/// <summary>The most characters the Description box takes, which a product sets to what its store keeps.</summary>
	[Category("Behavior"), DefaultValue(32767), Description("The most characters the Description box takes")]
	public int DescriptionMaxLength {
		get => _designer.DescriptionMaxLength;
		set => _designer.DescriptionMaxLength = value;
	}

	/// <summary>A designer is opened for a form and not from a registration, so the application does not open one again when it next starts.</summary>
	public override bool CanRestoreAtStartup => false;

	/// <summary>
	/// Whether closing the designer would lose something that was typed: a name, a description or a text that differs from the design as
	/// it was last saved, read or given. The host asks to save or discard it before it closes the designer.
	/// </summary>
	[Browsable(false)]
	public override bool HasUnsavedChanges => _designer.IsEdited;

	/// <summary>The menu the screen's commands are offered from, which is not named after the form the screen happens to design.</summary>
	protected override string CommandMenuText => "Form Designer";

	/// <summary>
	/// The question the host asks before it closes a designer whose name, description or text was changed: when its tab or window closes,
	/// when the program exits, and when a host that shows one screen at a time shows another.
	/// </summary>
	protected override string UnsavedChangesText {
		get {
			var name = _designer.FormName;
			return $"The form '{(name.Length > 0 ? name : "Form")}' has changes that are not saved.{Environment.NewLine}{Environment.NewLine}Save the changes, or discard them?";
		}
	}

	/// <summary>
	/// Stores the design as the screen holds it: a design that is not stored yet is created, and a stored one is replaced. A design the
	/// store refuses is not stored, and the screen keeps what was entered.
	/// </summary>
	/// <param name="cancellationToken">Ends the save.</param>
	/// <exception cref="InvalidOperationException">The store refused, and the message is its reasons, one to a line. Or the designer has no store.</exception>
	public async Task SaveFormAsync(CancellationToken cancellationToken = default) {
		// The view stores what it holds, and what the author typed while the design was being stored stays a change
		var saved = await _designer.SaveFormAsync(cancellationToken);
		if (!IsDisposed)
			StatusText = $"Saved the form '{saved.Name}'";
	}

	/// <summary>
	/// Drops what was changed. A stored design is read again from the store, and a design that is not stored yet returns to the design
	/// the screen was given.
	/// </summary>
	/// <param name="cancellationToken">Ends the read.</param>
	/// <exception cref="InvalidOperationException">The design is no longer stored, or the designer has no store.</exception>
	public async Task RevertFormAsync(CancellationToken cancellationToken = default) {
		// A stored design is read again on a worker
		var stored = _designer.Design.IsStored;
		await _designer.RevertFormAsync(cancellationToken);
		if (!IsDisposed)
			StatusText = stored ? $"Reverted to the form '{_designer.Design.Name}' as it was last saved" : "Reverted to the form it started from";
	}

	/// <summary>Shows the form in the print preview window, drawn from the text as it is now.</summary>
	/// <param name="cancellationToken">Ends the drawing, and closes the window.</param>
	/// <exception cref="InvalidOperationException">The text has an error, so the form cannot be drawn.</exception>
	public Task PrintPreviewAsync(CancellationToken cancellationToken = default) => _designer.PrintPreviewAsync(cancellationToken);

	/// <summary>
	/// The image of a command of the tool bar. Here it is null, for which the screen draws a symbol in the colour of the command's text.
	/// A product overrides it to show its own images, which the screen borrows and never disposes.
	/// </summary>
	/// <remarks>It is first asked while the screen is constructed, so an override reads nothing its own constructor sets.</remarks>
	/// <param name="command">The command.</param>
	/// <param name="pixelSize">The width and height the tool bar shows an image at, in device pixels.</param>
	protected virtual Image GetCommandImage(FormDesignerCommand command, int pixelSize) => null;

	/// <summary>
	/// The image of a snippet in the Insert menu. Here it is null, for which the screen draws the snippet's
	/// <see cref="MarkupEditorSnippet.Symbol"/> in the colour of the item's text. A product overrides it to show its own images,
	/// which the screen borrows and never disposes.
	/// </summary>
	/// <remarks>It is first asked while the screen is constructed, so an override reads nothing its own constructor sets.</remarks>
	/// <param name="snippet">One of the editor's snippets.</param>
	/// <param name="pixelSize">The width and height the menu shows an image at, in device pixels.</param>
	protected virtual Image GetSnippetImage(MarkupEditorSnippet snippet, int pixelSize) => null;

	/// <summary>Stores the design for the Save answer of the close question. A design the store refuses is reported, and the designer stays open.</summary>
	protected override Task SaveChangesAsync(CancellationToken cancellationToken) => SaveFormAsync(cancellationToken);

	/// <summary>Draws the command images again for the DPI of the display the screen moved to.</summary>
	protected override void OnDpiChangedAfterParent(EventArgs e) {
		// WinForms keeps tool strip images at the size they were created for
		base.OnDpiChangedAfterParent(e);
		ApplyCommandImages();
	}

	// Gives every command its image at the tool bar's logical 16 pixels for the current DPI.
	private void ApplyCommandImages() {
		// The tool bar is told the size, or it would scale the images back to 16 pixels
		var size = LogicalToDeviceUnits(16);
		_toolBar.ImageScalingSize = new Size(size, size);
		ApplyCommandImage(_saveButton, FormDesignerCommand.Save, ToolStripGlyphs.Save, size);
		ApplyCommandImage(_revertButton, FormDesignerCommand.Revert, ToolStripGlyphs.Revert, size);
		ApplyCommandImage(_insertButton, FormDesignerCommand.Insert, ToolStripGlyphs.Insert, size);
		ApplyCommandImage(_undoButton, FormDesignerCommand.Undo, ToolStripGlyphs.Undo, size);
		ApplyCommandImage(_redoButton, FormDesignerCommand.Redo, ToolStripGlyphs.Redo, size);
		ApplyCommandImage(_refreshPreviewButton, FormDesignerCommand.RefreshPreview, ToolStripGlyphs.Refresh, size);
		ApplyCommandImage(_printPreviewButton, FormDesignerCommand.PrintPreview, ToolStripGlyphs.Preview, size);

		// Each item of Insert shows the product's image of its snippet, or the snippet's symbol, or its name alone
		_insertButton.DropDown.ImageScalingSize = new Size(size, size);
		foreach (ToolStripItem item in _insertButton.DropDownItems) {
			var snippet = (MarkupEditorSnippet)item.Tag;
			var image = GetSnippetImage(snippet, size);
			if (image == null && snippet.Symbol != '\0') {
				image = ToolStripGlyphs.Create(snippet.Symbol, size, item.ForeColor);
				if (image != null)
					_drawnImages.Add(image);
			}
			item.Image = image;
		}
	}

	// A product's image is borrowed. A symbol the screen draws is kept until the screen is disposed, since a menu may still show it.
	private void ApplyCommandImage(ToolStripItem item, FormDesignerCommand command, char glyph, int size) {
		var image = GetCommandImage(command, size);
		if (image == null) {
			image = ToolStripGlyphs.Create(glyph, size, item.ForeColor);
			if (image != null)
				_drawnImages.Add(image);
		}
		item.Image = image;
	}

	// Releases the images the screen drew. The designer's Dispose calls it.
	private void ReleaseDesigner() {
		foreach (var image in _drawnImages)
			image.Dispose();
		_drawnImages.Clear();
	}

	// Shows the form's name and the changed mark in the caption, enables the commands that can run and has every other say what it requires.
	private void ShowState() {
		// The caption keeps the name the design was last saved under, so that the tab does not follow every key typed in the Name box
		if (IsDisposed)
			return;
		var design = _designer.Design;
		var name = (design.Name ?? string.Empty).Trim();
		Title = $"{(name.Length > 0 ? name : "Form")}{(HasChanges ? "*" : string.Empty)}";

		// Save and Revert wait for something to save or to drop
		ShowCommand(_saveButton, "Save the form", HasChanges ? null : "Requires a change");
		ShowCommand(
			_revertButton,
			design.IsStored ? "Drop the changes and read the form as it was last saved" : "Drop the changes and return to the form it started from",
			_designer.IsEdited ? null : "Requires a change"
		);

		// Insert needs something to insert, Undo and Redo follow the history of the text, and Print Preview the problems the editor last found
		ShowCommand(_insertButton, "Insert a field of a kind at the caret", _insertButton.DropDownItems.Count > 0 ? null : "Requires an editor that offers something to insert");
		ShowCommand(_undoButton, "Undo the last change of the text", Editor.CanUndo ? null : "Requires a change of the text to undo");
		ShowCommand(_redoButton, "Redo the change of the text that was undone", Editor.CanRedo ? null : "Requires an undone change of the text");
		ShowCommand(_printPreviewButton, "Show the form as it will print", Editor.HasErrors ? "Requires a form without errors" : null);
	}

	// A command that cannot run says why in the place where it otherwise says what it does.
	private static void ShowCommand(ToolStripItem command, string toolTip, string requirement) {
		command.Enabled = requirement == null;
		command.ToolTipText = requirement ?? toolTip;
	}

	private void InsertItem_Click(object sender, EventArgs e) => Editor.InsertSnippet((MarkupEditorSnippet)((ToolStripItem)sender).Tag);

	private async void SaveButton_Click(object sender, EventArgs e) => await ExecuteUiActionAsync("Save Form", () => SaveFormAsync(), true);

	private async void RevertButton_Click(object sender, EventArgs e)
		=> await ExecuteUiActionAsync("Revert Form", async () => {
			var question = _designer.Design.IsStored
				? $"Revert to the form '{_designer.Design.Name}' as it was last saved? What was changed since is lost."
				: "Revert to the form it started from? What was changed since is lost.";
			if (await DialogEx.ShowAsync(this, SystemIconType.Question, "Revert Form", question, "&No", "&Yes") == DialogExResult.Button2)
				await RevertFormAsync();
		}, true);

	private void UndoButton_Click(object sender, EventArgs e) => Editor.Undo();

	private void RedoButton_Click(object sender, EventArgs e) => Editor.Redo();

	private async void RefreshPreviewButton_Click(object sender, EventArgs e) => await ExecuteUiActionAsync("Refresh Preview", () => Editor.RefreshPreviewAsync());

	private async void PrintPreviewButton_Click(object sender, EventArgs e) => await ExecuteUiActionAsync("Print Preview", () => PrintPreviewAsync());
}
