// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// Designs one form inside a screen: its name and description above, and beneath them its text, as form markup or JSON, beside a live
/// preview of the form the text draws and the list of the text's problems. The form is kept by an <see cref="IFormDesignStore"/> the
/// product supplies, and the text is edited in a <see cref="FormMarkupEditor"/>, which a product may replace with one that inspects
/// as its store does.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FormDesignerScreen"/> shows one design in a view for as long as the screen lives. A screen that lists several designs
/// hosts one view under its list and shows the selected design in it with <see cref="ShowDesign"/>, which drops what was typed in
/// the design before, so such a screen asks about <see cref="IsEdited"/> first.
/// </para>
/// <para>
/// The view has no commands of its own. Its host offers Save, Revert and Print Preview from <see cref="SaveFormAsync"/>,
/// <see cref="RevertFormAsync"/> and <see cref="PrintPreviewAsync"/>, enables them from <see cref="HasChanges"/> and
/// <see cref="IsEdited"/>, and follows <see cref="DesignChanged"/>. Whether the editor shows its own tool strip is the host's choice.
/// </para>
/// <para>
/// <see cref="DesignChanged"/> is the view's announcement, and it is raised from the moment the view exists. The state event that
/// every <see cref="UserControlEx"/> has, <see cref="UserControlEx.StateChanged"/>, keeps its meaning: it reports what the person
/// edits once the control has loaded, and a design that the host shows or that was saved is no edit, so a parent that follows its
/// children for changes hears nothing of it.
/// </para>
/// </remarks>
public partial class FormDesignerView : UserControlEx {
	// The design as it was last shown, saved or read
	private FormDesign _design = new(string.Empty, string.Empty, string.Empty);

	/// <summary>
	/// Raised when what the view holds may have changed: another design is shown, a design was saved or reverted, something is typed, or
	/// the editor found the text's problems. A design that is put in the controls is announced once, when it is all there.
	/// </summary>
	public event EventHandlerEx DesignChanged;

	/// <summary>Creates the view of an empty design with an editor as the Framework provides it.</summary>
	public FormDesignerView() : this(new FormMarkupEditor()) {
	}

	/// <summary>Creates the view of an empty design with an editor of the product's own.</summary>
	/// <param name="editor">Edits the text, set up with the product's snippets, themes and preparer. The view takes it as its own and disposes it.</param>
	public FormDesignerView(FormMarkupEditor editor) {
		// The editor fills the view under the details
		Guard.ArgumentNotNull(editor, nameof(editor));
		Editor = editor;
		InitializeComponent();
		editor.Name = "_editor";
		editor.Dock = DockStyle.Fill;
		_editorPanel.Controls.Add(editor);
		editor.MarkupChanged += NotifyTyped;
		editor.ProblemsChanged += NotifyTyped;
	}

	/// <summary>The editor of the form's text.</summary>
	[Browsable(false)]
	public FormMarkupEditor Editor { get; }

	/// <summary>Keeps the designs. Without one the view shows and edits a design and cannot save it.</summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IFormDesignStore Store { get; set; }

	/// <summary>The design as it was last shown, saved or read. It does not hold what is being typed.</summary>
	[Browsable(false)]
	public FormDesign Design => _design;

	/// <summary>The name as the Name box holds it now, without the blanks around it.</summary>
	[Browsable(false)]
	public string FormName => _nameTextBox.Text.Trim();

	/// <summary>Whether the name, the description or the text differs from the design as it was last shown, saved or read.</summary>
	[Browsable(false)]
	public bool IsEdited
		=> Editor.HasChanges || _nameTextBox.Text != (_design.Name ?? string.Empty) || _descriptionTextBox.Text != (_design.Description ?? string.Empty);

	/// <summary>Whether the view holds something that is not saved: a design that is not stored yet, or one that <see cref="IsEdited"/>.</summary>
	[Browsable(false)]
	public bool HasChanges => !_design.IsStored || IsEdited;

	/// <summary>The most characters the Name box takes, which a product sets to what its store keeps.</summary>
	[Category("Behavior"), DefaultValue(32767), Description("The most characters the Name box takes")]
	public int NameMaxLength {
		get => _nameTextBox.MaxLength;
		set => _nameTextBox.MaxLength = value;
	}

	/// <summary>The most characters the Description box takes, which a product sets to what its store keeps.</summary>
	[Category("Behavior"), DefaultValue(32767), Description("The most characters the Description box takes")]
	public int DescriptionMaxLength {
		get => _descriptionTextBox.MaxLength;
		set => _descriptionTextBox.MaxLength = value;
	}

	/// <summary>
	/// Shows a design, which drops what was typed in the design before and the history of its text, so that Undo never brings the
	/// text of another form back.
	/// </summary>
	/// <param name="design">A stored design as it was read, or a new design that <see cref="SaveFormAsync"/> then creates.</param>
	public void ShowDesign(FormDesign design) {
		Guard.ArgumentNotNull(design, nameof(design));
		_design = design;
		ShowHeldDesign();
	}

	/// <summary>
	/// Stores the design as the view holds it: a design that is not stored yet is created, and a stored one is replaced. A design the
	/// store refuses is not stored, and the view keeps what was entered.
	/// </summary>
	/// <param name="cancellationToken">Ends the save.</param>
	/// <returns>The design as the store stored it, which the view then shows.</returns>
	/// <exception cref="InvalidOperationException">The store refused, and the message is its reasons, one to a line. Or the view has no store.</exception>
	public async Task<FormDesign> SaveFormAsync(CancellationToken cancellationToken = default) {
		// The design as the controls hold it, under the key it was read with
		if (Store == null)
			throw new InvalidOperationException("The designer has no store to save the form to.");
		var candidate = _design with { Name = _nameTextBox.Text, Description = _descriptionTextBox.Text, Markup = Editor.MarkupText };

		// Stored on a worker. A refusal leaves the store and the view as they were
		var store = Store;
		var result = await Task.Run(() => store.SaveAsync(candidate, cancellationToken), cancellationToken);
		Guard.Ensure(result != null, "A form design store returns a result.");
		if (result.IsFailure)
			throw new InvalidOperationException(string.Join(Environment.NewLine, result.ErrorMessages));
		var saved = result.Value;
		Guard.Ensure(saved is { IsStored: true }, "A form design store returns the design it stored, with its key.");
		if (IsDisposed)
			return saved;

		// The view now compares with what was stored. What the author typed while the design was being stored stays a change
		_design = saved;
		using (EnterUpdateScope(FinishedUpdateBehaviour.DoNothing)) {
			if (Editor.MarkupText == candidate.Markup) {
				if (saved.Markup == candidate.Markup)
					Editor.AcceptChanges();
				else
					Editor.MarkupText = saved.Markup ?? string.Empty;
			}
			if (_nameTextBox.Text == candidate.Name)
				_nameTextBox.Text = saved.Name ?? string.Empty;
			if (_descriptionTextBox.Text == candidate.Description)
				_descriptionTextBox.Text = saved.Description ?? string.Empty;
		}
		NotifyDesignChanged();
		return saved;
	}

	/// <summary>
	/// Drops what was changed. A stored design is read again from the store, and a design that is not stored yet returns to the design
	/// the view was shown.
	/// </summary>
	/// <param name="cancellationToken">Ends the read.</param>
	/// <exception cref="InvalidOperationException">The design is no longer stored, or the view has no store.</exception>
	public async Task RevertFormAsync(CancellationToken cancellationToken = default) {
		// The stored design is read on a worker
		var design = _design;
		if (design.IsStored) {
			if (Store == null)
				throw new InvalidOperationException("The designer has no store to read the form from.");
			var store = Store;
			var stored = await Task.Run(() => store.FetchAsync(design, cancellationToken), cancellationToken);
			if (stored == null)
				throw new InvalidOperationException($"The form '{design.Name}' is no longer stored.");
			if (IsDisposed)
				return;
			_design = stored;
		}
		ShowHeldDesign();
	}

	/// <summary>Shows the form in the print preview window, drawn from the text as it is now.</summary>
	/// <param name="cancellationToken">Ends the drawing, and closes the window.</param>
	/// <exception cref="InvalidOperationException">The text has an error, so the form cannot be drawn.</exception>
	public async Task PrintPreviewAsync(CancellationToken cancellationToken = default) {
		// The form is drawn on a worker, as the preview beside the text draws it
		var name = FormName;
		var text = Editor.MarkupText;
		var editor = Editor;
		var document = await Task.Run(() => editor.RenderAsync(text, cancellationToken), cancellationToken);
		if (document == null)
			throw new InvalidOperationException("The form cannot be drawn while its text has errors. They are listed under the text.");
		if (!IsDisposed)
			await VisualPrintPreviewForm.ShowAsync(FindForm(), name.Length > 0 ? name : "Form", document, cancellationToken);
	}

	// Puts the held design in the controls, which drops what was typed. Loading the text makes it the text the editor compares with.
	// The control's update scope holds what the controls report meanwhile, so that the design is announced once and is no edit.
	private void ShowHeldDesign() {
		using (EnterUpdateScope(FinishedUpdateBehaviour.DoNothing)) {
			_nameTextBox.Text = _design.Name ?? string.Empty;
			_descriptionTextBox.Text = _design.Description ?? string.Empty;
			Editor.MarkupText = _design.Markup ?? string.Empty;
		}
		NotifyDesignChanged();
	}

	private void NotifyDesignChanged() {
		if (!IsDisposed)
			DesignChanged?.Invoke();
	}

	// What a control reports while a design is being put in the controls is part of that design, which is announced when it is all there.
	private void NotifyTyped() {
		if (!Updating)
			NotifyDesignChanged();
	}

	private void DetailTextBox_TextChanged(object sender, EventArgs e) => NotifyTyped();
}
