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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

/// <summary>
/// The foundation of a markup editor: a plain-text editor on the left, a live preview of what the text makes on the right, and beneath the
/// text the list of its problems, each of which moves the caret to its line and column. A derived editor overrides
/// <see cref="BuildPreviewAsync"/>, the step that reads the text and returns the document to show and the problems to list.
/// <see cref="PageMarkupEditor"/> and <see cref="FormMarkupEditor"/> are the editors of the visual renderer's page and form markup, and a
/// product derives from either to fill in sample data or to add problems of its own.
/// </summary>
/// <remarks>
/// <para>
/// Used as it is, the control shows its text as HTML. It is concrete so that the Windows Forms designer can open the editors derived from it.
/// </para>
/// <para>
/// The preview follows the text a short pause after the author stops typing. When a text gives no document, as a form with errors does,
/// the preview keeps the document it showed last and <see cref="IsPreviewCurrent"/> is false. A host reads <see cref="MarkupText"/>,
/// <see cref="HasChanges"/>, <see cref="Problems"/> and <see cref="HasErrors"/>, and offers text to insert through
/// <see cref="Snippets"/>, which the control lists in the Insert drop-down of its tool strip. A host with a tool bar of its own hides the
/// strip with <see cref="ShowToolStrip"/> and calls <see cref="InsertText"/>, <see cref="Undo"/>, <see cref="Redo"/> and
/// <see cref="RefreshPreviewAsync"/> from its commands. Every member is used on the thread of the control's window.
/// </para>
/// </remarks>
public partial class MarkupEditorBase : UserControlEx {

	/// <summary>Raised after the text changed, by the author or by the host.</summary>
	public event EventHandlerEx MarkupChanged;

	/// <summary>Raised after <see cref="Problems"/> changed.</summary>
	public event EventHandlerEx ProblemsChanged;

	/// <summary>The default of <see cref="PreviewDelay"/>, in milliseconds.</summary>
	public const int DefaultPreviewDelay = 400;

	private readonly CancellationTokenSource _lifetime = new();
	private Throttle _pause = new(TimeSpan.FromMilliseconds(DefaultPreviewDelay), ThrottleMode.NotifyOnEventBurstFinished);
	private string _acceptedText = string.Empty;
	private string _lineBreak = Environment.NewLine;
	private int _refreshes;

	/// <summary>Creates an editor without text.</summary>
	public MarkupEditorBase() {
		// The icons are drawn for the DPI the control is created at, and the token source that ends awaited refreshes is released with the control
		InitializeComponent();
		Disposables.Add(_lifetime);
		ApplyGlyphs();
		UpdateCommands();
	}

	/// <summary>
	/// The text. Reading it returns the author's text with the line breaks of the text that was last set, which are those of Windows for a
	/// text without any. Setting it loads a text: it becomes the accepted text, so <see cref="HasChanges"/> is false, the undo history
	/// is emptied and the caret returns to the start.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public string MarkupText {
		get => _lineBreak == "\n" ? EditorText : EditorText.Replace("\n", _lineBreak);
		set {
			// The edit control keeps one character for a line break, so the kind the text came with is remembered for reading it back
			value ??= string.Empty;
			_lineBreak = value.Contains("\r\n") ? "\r\n" : value.Contains('\n') ? "\n" : Environment.NewLine;
			_acceptedText = value.Replace("\r\n", "\n").Replace('\r', '\n');
			_editor.Text = _acceptedText;
			_editor.ClearUndo();

			// Placing the caret gives an edit control that had no window one, and with its window the control reports the change of its text
			_editor.Select(0, 0);
			UpdateCommands();
		}
	}

	/// <summary>Whether the text differs from the text that was last set or accepted.</summary>
	[Browsable(false)]
	public bool HasChanges => !string.Equals(EditorText, _acceptedText, StringComparison.Ordinal);

	/// <summary>
	/// The problems of the text as the last refresh found them, in the order of their places. They are those of the current text once
	/// <see cref="RefreshPreviewAsync"/> has completed.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public MarkupEditorProblem[] Problems {
		get => (MarkupEditorProblem[])field.Clone();
		private set;
	} = [];

	/// <summary>Whether one of <see cref="Problems"/> is an error, so that the text cannot be used as it is.</summary>
	[Browsable(false)]
	public bool HasErrors => Problems.Any(problem => problem.IsError);

	/// <summary>
	/// Whether the preview shows the current text. It is false while the author types, when the text gives no document and when the
	/// browser engine is not available, which <see cref="VisualRendererView.EngineProblem"/> of <see cref="View"/> explains.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public bool IsPreviewCurrent { get; private set; }

	/// <summary>The line the caret is on, counted from 1.</summary>
	[Browsable(false)]
	public int CaretLine => _editor.GetLineFromCharIndex(_editor.SelectionStart) + 1;

	/// <summary>The column the caret is at, counted from 1, where a tab is one column.</summary>
	[Browsable(false)]
	public int CaretColumn => _editor.SelectionStart - _editor.GetFirstCharIndexFromLine(_editor.GetLineFromCharIndex(_editor.SelectionStart)) + 1;

	/// <summary>Whether the author has a change to take back.</summary>
	[Browsable(false)]
	public bool CanUndo => _editor.CanUndo;

	/// <summary>Whether the author took back a change that can be made again.</summary>
	[Browsable(false)]
	public bool CanRedo => _editor.CanRedo;

	/// <summary>
	/// The texts the host offers to insert, which the Insert drop-down of the tool strip lists by name in this order, each with its
	/// <see cref="MarkupEditorSnippet.Symbol"/> when it has one. The command is absent while there are none.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public MarkupEditorSnippet[] Snippets {
		get => (MarkupEditorSnippet[])field.Clone();
		set {
			// The items of the snippets before are the control's to release
			var snippets = value == null ? Array.Empty<MarkupEditorSnippet>() : (MarkupEditorSnippet[])value.Clone();
			Guard.Argument(snippets.All(snippet => snippet?.Name != null && snippet.Text != null), nameof(value), "Every snippet has a name and a text.");
			field = snippets;
			var replaced = _insertButton.DropDownItems.Cast<ToolStripItem>().ToArray();
			_insertButton.DropDownItems.Clear();
			foreach (var item in replaced) {
				item.ReplaceImage(null);
				item.Dispose();
			}

			// An ampersand in a name is a character of the name and no access key
			foreach (var snippet in field) {
				var item = _insertButton.DropDownItems.Add(snippet.Name.Replace("&", "&&"));
				item.Tag = snippet;
				item.Click += SnippetItemClick;
			}
			ApplySnippetGlyphs(LogicalToDeviceUnits(16));
			UpdateCommands();
		}
	} = [];

	/// <summary>
	/// Supplies the files the previewed document refers to by relative address, such as its images, or null when it refers to none.
	/// It takes effect with the next refresh.
	/// </summary>
	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IVisualResourceProvider Resources { get; set; }

	/// <summary>How long the author must pause typing before the preview is built again, in milliseconds.</summary>
	[Category("Behavior")]
	[DefaultValue(DefaultPreviewDelay)]
	public int PreviewDelay {
		get;
		set {
			// A pause that is already awaited ends with the delay it began with
			Guard.Argument(value >= 0, nameof(value), "The delay is zero or more milliseconds.");
			field = value;
			_pause = new Throttle(TimeSpan.FromMilliseconds(value), ThrottleMode.NotifyOnEventBurstFinished);
		}
	} = DefaultPreviewDelay;

	/// <summary>Whether the author can only read the text. Inserting, undoing and redoing are then not available.</summary>
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool ReadOnly {
		get => _editor.ReadOnly;
		set {
			// The commands say why they are not available
			_editor.ReadOnly = value;
			UpdateCommands();
		}
	}

	/// <summary>
	/// Whether the control shows its own tool strip with Insert, Undo, Redo and Refresh Preview. A host that offers these commands in its
	/// own tool bar hides the strip and calls the control's methods.
	/// </summary>
	[Category("Appearance")]
	[DefaultValue(true)]
	public bool ShowToolStrip {
		get => field;
		set => _toolStrip.Visible = field = value;
	} = true;

	/// <summary>The view that shows the preview, for a host that sets its data folder or its link and resource policy, or captures the preview.</summary>
	[Browsable(false)]
	public VisualRendererView View => _view;

	// The text as the edit control keeps it, with one line feed for every line break whatever the control returns for one.
	private string EditorText => _editor.Text.Replace("\r\n", "\n").Replace('\r', '\n');

	/// <summary>
	/// Builds the preview from the current text now, without waiting for the author to pause, and completes when <see cref="Problems"/> are
	/// those of the text and the view has loaded the document the text gives. A step that fails becomes a problem of the text, and an engine
	/// that is not available leaves <see cref="IsPreviewCurrent"/> false, so the call fails only when it is cancelled. On a design surface
	/// nothing is built.
	/// </summary>
	/// <param name="cancellationToken">Ends the wait.</param>
	public async Task RefreshPreviewAsync(CancellationToken cancellationToken = default) {
		// The status line says that a refresh runs for as long as one does
		ObjectDisposedException.ThrowIf(IsDisposed || Disposing, this);
		Guard.Ensure(!InvokeRequired, "An editor is used on the thread of its window.");
		if (IsDesignHosted)
			return;
		using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime.Token);
		var text = MarkupText;
		_refreshes++;
		UpdateStatus();
		using var finished = Tools.Scope.ExecuteOnDispose(() => {
			_refreshes--;
			if (!IsDisposed && !Disposing)
				UpdateStatus();
		});

		// The step runs on a worker thread, and a step that fails is a problem of the text and no failure of the editor
		MarkupEditorPreview preview;
		try {
			preview = await Task.Run(() => BuildPreviewAsync(text, cancellation.Token), cancellation.Token);
		} catch (Exception error) {
			cancellation.Token.ThrowIfCancellationRequested();
			preview = new MarkupEditorPreview(null, [new MarkupEditorProblem(LogLevel.Error, 0, 0, $"The preview could not be built. {error.ToUserMessage()}")]);
		}
		cancellation.Token.ThrowIfCancellationRequested();
		Guard.Ensure(preview != null, "The build step of a markup editor returns a preview.");

		// When the author typed on meanwhile, this result is of an older text, and the refresh that typing asked for brings the current one
		if (!string.Equals(text, MarkupText, StringComparison.Ordinal))
			return;

		// The problems are listed whatever becomes of the document. The editor keeps a list of its own, since the step may keep the array it returned.
		var problems = preview.Problems == null ? Array.Empty<MarkupEditorProblem>() : (MarkupEditorProblem[])preview.Problems.Clone();
		Problems = problems;
		_problemsList.BeginUpdate();
		_problemsList.Items.Clear();
		foreach (var problem in problems)
			_problemsList.Items.Add(
				new ListViewItem(new[] {
					problem.Severity.ToString(),
					problem.Line > 0 ? problem.Line.ToString() : string.Empty,
					problem.Line > 0 && problem.Column > 0 ? problem.Column.ToString() : string.Empty,
					problem.Message
				}) { Tag = problem, ToolTipText = problem.Message }
			);
		_problemsList.EndUpdate();
		NotifyProblemsChanged();

		// A text that gives no document leaves the last one in the view, and an engine that is missing says so in the view
		IsPreviewCurrent = false;
		if (preview.Document == null)
			return;
		try {
			await _view.ShowAsync(preview.Document, cancellation.Token);
			IsPreviewCurrent = string.Equals(text, MarkupText, StringComparison.Ordinal);
		} catch (VisualRendererEngineException) {
			IsPreviewCurrent = false;
		}
	}

	/// <summary>Makes the text as it is now the accepted text, as after the host saved it, so that <see cref="HasChanges"/> is false.</summary>
	public void AcceptChanges() => _acceptedText = EditorText;

	/// <summary>Puts a text in place of the selection, or at the caret when nothing is selected, and leaves the caret after it. The author can undo it.</summary>
	/// <param name="text">The text to insert.</param>
	/// <exception cref="InvalidOperationException">The editor is read-only.</exception>
	public void InsertText(string text) {
		// A read-only text changes only when the host sets it
		Guard.ArgumentNotNull(text, nameof(text));
		Guard.Ensure(!ReadOnly, "The markup is read-only.");
		_editor.SelectedText = text;
	}

	/// <summary>
	/// Puts a snippet in place of the selection, or at the caret when nothing is selected, laid out as <see cref="MarkupEditorSnippet.LayOutAt"/>
	/// says: indented as the caret's line, and on a line of its own when an element is put before the first text of a line. The author can
	/// undo it. The Insert menu of the tool strip inserts its snippets so.
	/// </summary>
	/// <param name="snippet">One of <see cref="Snippets"/>, or another snippet.</param>
	/// <exception cref="InvalidOperationException">The editor is read-only.</exception>
	public void InsertSnippet(MarkupEditorSnippet snippet) {
		Guard.ArgumentNotNull(snippet, nameof(snippet));
		InsertText(snippet.LayOutAt(MarkupText, CaretLine, CaretColumn));
	}

	/// <summary>
	/// Draws a text as the preview draws it, for a host that prints the document or shows it elsewhere. It runs the build step alone, which
	/// reads the editor's settings and none of its controls, so a host may call it on a worker thread.
	/// </summary>
	/// <param name="text">The text to draw, which need not be the text the editor holds.</param>
	/// <param name="cancellationToken">Ends the drawing.</param>
	/// <returns>The document, or null when the text gives none, as a form with errors does.</returns>
	public async Task<VisualRendererDocument> RenderAsync(string text, CancellationToken cancellationToken = default)
		=> (await BuildPreviewAsync(text ?? string.Empty, cancellationToken))?.Document;

	/// <summary>Moves the caret to a line and column and scrolls it into view. A place outside the text becomes the nearest place inside it.</summary>
	/// <param name="line">The line, counted from 1.</param>
	/// <param name="column">The column, counted from 1, where a tab is one column.</param>
	public void MoveCaret(int line, int column) {
		// A line ends before its line break, and the last line at the end of the text
		var index = line.ClipTo(1, _editor.GetLineFromCharIndex(_editor.TextLength) + 1) - 1;
		var start = _editor.GetFirstCharIndexFromLine(index);
		var next = _editor.GetFirstCharIndexFromLine(index + 1);
		var length = (next < 0 ? _editor.TextLength : next - 1) - start;
		_editor.Select(start + column.ClipTo(1, length + 1) - 1, 0);
		_editor.ScrollToCaret();
	}

	/// <summary>Moves the caret to the place of a problem and gives the text the keyboard, as activating the problem in the list does.</summary>
	/// <param name="problem">One of <see cref="Problems"/>, or a problem the host found itself.</param>
	public void GoToProblem(MarkupEditorProblem problem) {
		// A problem without a place leaves the caret where it is
		Guard.ArgumentNotNull(problem, nameof(problem));
		if (problem.Line > 0)
			MoveCaret(problem.Line, Math.Max(problem.Column, 1));
		_editor.Focus();
	}

	/// <summary>Takes back the author's last change.</summary>
	public void Undo() => _editor.Undo();

	/// <summary>Makes the change again that the author took back last.</summary>
	public void Redo() => _editor.Redo();

	/// <summary>Calls <see cref="OnMarkupChanged"/> and then raises <see cref="MarkupChanged"/>.</summary>
	protected void NotifyMarkupChanged() {
		// The hook runs before the observers
		OnMarkupChanged();
		MarkupChanged?.Invoke();
	}

	/// <summary>Lets a derived editor react to a change of the text before the observers.</summary>
	protected virtual void OnMarkupChanged() {
	}

	/// <summary>Calls <see cref="OnProblemsChanged"/> and then raises <see cref="ProblemsChanged"/>.</summary>
	protected void NotifyProblemsChanged() {
		// The hook runs before the observers
		OnProblemsChanged();
		ProblemsChanged?.Invoke();
	}

	/// <summary>Lets a derived editor react to a change of <see cref="Problems"/> before the observers.</summary>
	protected virtual void OnProblemsChanged() {
	}

	/// <summary>
	/// The build step: reads the text and returns the document that shows it and the problems to list. A derived editor overrides it, or
	/// overrides the narrower steps of <see cref="PageMarkupEditor"/> and <see cref="FormMarkupEditor"/>. Here the text is shown as HTML.
	/// </summary>
	/// <remarks>
	/// The step runs on a worker thread. It reads the editor's settings, such as <see cref="Resources"/>, and never its controls. An
	/// exception it throws is listed as one error without a place. A preview without a document keeps the document the view showed last.
	/// </remarks>
	/// <param name="text">The text as <see cref="MarkupText"/> returned it when the refresh began.</param>
	/// <param name="cancellationToken">Signalled when the editor is disposed or the refresh is cancelled.</param>
	protected virtual Task<MarkupEditorPreview> BuildPreviewAsync(string text, CancellationToken cancellationToken)
		=> Task.FromResult(new MarkupEditorPreview(new VisualRendererDocument(text, Resources), []));

	/// <summary>The editor does its own reporting of a change, so the changes of its parts are not reported a second time.</summary>
	protected override bool ShouldObserveChildStateChanges(Control child) => false;

	/// <summary>Builds the first preview when the control comes on screen.</summary>
	protected override async void OnLoad(EventArgs e) {
		// A design surface previews nothing
		base.OnLoad(e);
		if (IsDesignHosted)
			return;
		await RefreshUnlessGoneAsync(CancellationToken.None);
	}

	// Whether the editor stands on a design surface, where nothing is previewed: on its own, or as a part of a control that is being
	// designed. The parts of a designed control have no site of their own, so the editor does not know that from itself.
	private bool IsDesignHosted {
		get {
			if (DesignMode || Tools.Runtime.IsDesignMode)
				return true;
			for (var ancestor = Parent; ancestor != null; ancestor = ancestor.Parent)
				if (ancestor.Site is { DesignMode: true })
					return true;
			return false;
		}
	}

	/// <summary>Draws the command icons again for the DPI of the display the control moved to.</summary>
	protected override void OnDpiChangedAfterParent(EventArgs e) {
		// WinForms keeps tool strip images at the size they were created for
		base.OnDpiChangedAfterParent(e);
		ApplyGlyphs();
	}

	// Refreshes on the control's own account, where a control that went away meanwhile is no failure.
	private async Task RefreshUnlessGoneAsync(CancellationToken cancellationToken)
		=> _ = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(
			() => RefreshPreviewAsync(cancellationToken),
			error => error is OperationCanceledException or ObjectDisposedException
		);

	// Draws the command icons at the tool strip's logical 16 pixels for the current DPI.
	private void ApplyGlyphs() {
		// The tool strip is told the size, or it would scale the images back to 16 pixels
		var size = LogicalToDeviceUnits(16);
		_toolStrip.ImageScalingSize = new Size(size, size);
		ToolStripGlyphs.Apply(_insertButton, ToolStripGlyphs.Insert, size);
		ToolStripGlyphs.Apply(_undoButton, ToolStripGlyphs.Undo, size);
		ToolStripGlyphs.Apply(_redoButton, ToolStripGlyphs.Redo, size);
		ToolStripGlyphs.Apply(_refreshButton, ToolStripGlyphs.Refresh, size);
		ApplySnippetGlyphs(size);
	}

	// Draws the symbol of each snippet that has one beside its name in the Insert drop-down, at the size of the command icons.
	private void ApplySnippetGlyphs(int size) {
		// The drop-down is told the size too. An item whose snippet has no symbol shows its name alone
		_insertButton.DropDown.ImageScalingSize = new Size(size, size);
		foreach (ToolStripItem item in _insertButton.DropDownItems)
			item.ReplaceImage(item.Tag is MarkupEditorSnippet { Symbol: not '\0' } snippet ? ToolStripGlyphs.Create(snippet.Symbol, size, item.ForeColor) : null);
	}

	// Ends the refreshes that are still awaited and releases the icons, which the control drew and owns. The designer's Dispose calls it.
	private void ReleaseEditor() {
		// A control may be disposed twice, and the token source is gone the second time. A tool strip item does not dispose its image.
		if (!IsDisposed)
			_lifetime.Cancel();
		foreach (ToolStripItem item in _toolStrip.Items)
			item.ReplaceImage(null);
		foreach (ToolStripItem item in _insertButton.DropDownItems)
			item.ReplaceImage(null);
	}

	// Enables the commands that can run now, and has every other command say in its tool tip what it waits for.
	private void UpdateCommands() {
		// Insert is a command only while the host offers snippets
		var readOnly = _editor.ReadOnly ? "Not available, because the markup is read-only" : null;
		_insertButton.Visible = _insertSeparator.Visible = _insertButton.DropDownItems.Count > 0;
		_insertButton.Enabled = readOnly == null;
		_insertButton.ToolTipText = readOnly ?? "Insert a snippet at the caret";

		// Undo and Redo follow the history of the edit control
		_undoButton.Enabled = readOnly == null && _editor.CanUndo;
		_undoButton.ToolTipText = readOnly ?? (_editor.CanUndo ? "Undo the last change (Ctrl+Z)" : "Not available, because there is no change to undo");
		_redoButton.Enabled = readOnly == null && _editor.CanRedo;
		_redoButton.ToolTipText = readOnly ?? (_editor.CanRedo ? "Redo the change that was undone (Ctrl+Y)" : "Not available, because no change was undone");
	}

	// Shows where the caret is, how many problems the text has and whether the preview shows the text.
	private void UpdateStatus() {
		// Errors are counted apart from the remarks that leave the text usable
		var problems = Problems;
		var errors = problems.Count(problem => problem.IsError);
		var warnings = problems.Length - errors;
		_problemsLabel.Text = (errors, warnings) switch {
			(0, 0) => "No problems",
			(_, 0) => errors == 1 ? "1 error" : $"{errors} errors",
			(0, _) => warnings == 1 ? "1 warning" : $"{warnings} warnings",
			_ => $"{(errors == 1 ? "1 error" : $"{errors} errors")}, {(warnings == 1 ? "1 warning" : $"{warnings} warnings")}"
		};

		// The caret is asked of the edit control's window, which a control that was never on screen does not have yet
		if (_editor.IsHandleCreated)
			_caretLabel.Text = $"Ln {CaretLine}, Col {CaretColumn}";

		// The preview says which text it shows
		_previewLabel.Text = _refreshes > 0
			? "Updating preview"
			: IsPreviewCurrent
				? "Preview is current"
				: _view.EngineState == VisualRendererEngineState.Unavailable
					? "No preview, because the browser engine is not available"
					: _view.Document != null ? "Preview shows the last markup that could be shown" : "No preview";
	}

	// The author changed the text, or the host set it.
	private void EditorTextChanged(object sender, EventArgs e) {
		// The preview is of the text before, until the refresh that follows the author's pause
		IsPreviewCurrent = false;
		UpdateCommands();
		UpdateStatus();
		NotifyMarkupChanged();
		NotifyStateChanged();

		// A control that is not on screen yet builds its first preview when it gets there, and one on a design surface builds none.
		// The pause is awaited off the UI thread.
		if (Loaded && !IsDesignHosted)
			_ = _pause.ExecuteAsync(
				() => Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(
					() => this.InvokeAsyncEx(RefreshPreviewAsync, _lifetime.Token),
					error => error is OperationCanceledException or ObjectDisposedException
				)
			);
	}

	// The caret moved.
	private void EditorSelectionChanged(object sender, EventArgs e) => UpdateStatus();

	// Keeps the text plain, which the rich edit control beneath would otherwise format.
	private void EditorKeyDown(object sender, KeyEventArgs e) {
		// The clipboard may hold formatted text or a picture, of which the markup takes the plain text
		if (e.KeyData is (Keys.Control | Keys.V) or (Keys.Shift | Keys.Insert)) {
			e.SuppressKeyPress = true;
			if (!_editor.ReadOnly)
				_editor.Paste(DataFormats.GetFormat(DataFormats.UnicodeText));
			return;
		}

		// Of the chords with Ctrl the edit control gets those that edit and move, since its others format text. AltGr is Ctrl with Alt and types a character.
		if (e.Control && !e.Alt && e.KeyCode is not (Keys.ControlKey or Keys.ShiftKey or Keys.A or Keys.C or Keys.X or Keys.Y or Keys.Z or Keys.Insert or Keys.Delete
			or Keys.Back or Keys.Home or Keys.End or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown))
			e.SuppressKeyPress = true;
	}

	// The author activated a problem of the list, with a double click or the Enter key.
	private void ProblemsListItemActivate(object sender, EventArgs e) {
		// Activation follows selection, so one item is selected
		if (_problemsList.SelectedItems.Count > 0)
			GoToProblem((MarkupEditorProblem)_problemsList.SelectedItems[0].Tag);
	}

	// The problem's text takes the width the other columns leave.
	private void ProblemsListResize(object sender, EventArgs e)
		=> _messageColumn.Width = Math.Max(_severityColumn.Width, _problemsList.ClientSize.Width - _severityColumn.Width - _lineColumn.Width - _columnColumn.Width);

	// A snippet of the Insert drop-down.
	private void SnippetItemClick(object sender, EventArgs e) {
		// The author goes on typing after the inserted text
		InsertSnippet((MarkupEditorSnippet)((ToolStripItem)sender).Tag);
		_editor.Focus();
	}

	// The Undo command.
	private void UndoButtonClick(object sender, EventArgs e) => Undo();

	// The Redo command.
	private void RedoButtonClick(object sender, EventArgs e) => Redo();

	// The Refresh Preview command.
	private async void RefreshButtonClick(object sender, EventArgs e) => await RefreshUnlessGoneAsync(CancellationToken.None);

	// The status line follows the engine, which may be missing or stop.
	private void ViewEngineStateChanged() => UpdateStatus();
}
