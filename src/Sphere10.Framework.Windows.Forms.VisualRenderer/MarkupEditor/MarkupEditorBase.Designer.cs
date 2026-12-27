// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

partial class MarkupEditorBase {
	/// <summary>
	/// Required designer variable.
	/// </summary>
	private System.ComponentModel.IContainer components = null;

	/// <summary>
	/// Clean up any resources being used.
	/// </summary>
	/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
	protected override void Dispose(bool disposing) {
		if (disposing) {
			ReleaseEditor();
			components?.Dispose();
		}
		base.Dispose(disposing);
	}

	#region Component Designer generated code

	/// <summary>
	/// Required method for Designer support - do not modify
	/// the contents of this method with the code editor.
	/// </summary>
	private void InitializeComponent() {
		_toolStrip = new System.Windows.Forms.ToolStrip();
		_insertButton = new System.Windows.Forms.ToolStripDropDownButton();
		_insertSeparator = new System.Windows.Forms.ToolStripSeparator();
		_undoButton = new System.Windows.Forms.ToolStripButton();
		_redoButton = new System.Windows.Forms.ToolStripButton();
		_refreshSeparator = new System.Windows.Forms.ToolStripSeparator();
		_refreshButton = new System.Windows.Forms.ToolStripButton();
		_statusStrip = new System.Windows.Forms.StatusStrip();
		_caretLabel = new System.Windows.Forms.ToolStripStatusLabel();
		_problemsLabel = new System.Windows.Forms.ToolStripStatusLabel();
		_previewLabel = new System.Windows.Forms.ToolStripStatusLabel();
		_mainSplit = new System.Windows.Forms.SplitContainer();
		_editorSplit = new System.Windows.Forms.SplitContainer();
		_editor = new System.Windows.Forms.RichTextBox();
		_problemsList = new System.Windows.Forms.ListView();
		_severityColumn = new System.Windows.Forms.ColumnHeader();
		_lineColumn = new System.Windows.Forms.ColumnHeader();
		_columnColumn = new System.Windows.Forms.ColumnHeader();
		_messageColumn = new System.Windows.Forms.ColumnHeader();
		_view = new Sphere10.Framework.Windows.Forms.VisualRenderer.VisualRendererView();
		_toolStrip.SuspendLayout();
		_statusStrip.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)_mainSplit).BeginInit();
		_mainSplit.Panel1.SuspendLayout();
		_mainSplit.Panel2.SuspendLayout();
		_mainSplit.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)_editorSplit).BeginInit();
		_editorSplit.Panel1.SuspendLayout();
		_editorSplit.Panel2.SuspendLayout();
		_editorSplit.SuspendLayout();
		SuspendLayout();
		//
		// _toolStrip
		//
		_toolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
		_toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _insertButton, _insertSeparator, _undoButton, _redoButton, _refreshSeparator, _refreshButton });
		_toolStrip.Location = new System.Drawing.Point(0, 0);
		_toolStrip.Name = "_toolStrip";
		_toolStrip.Size = new System.Drawing.Size(960, 25);
		_toolStrip.TabIndex = 1;
		//
		// _insertButton
		//
		_insertButton.AccessibleName = "Insert";
		_insertButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		_insertButton.Name = "_insertButton";
		_insertButton.Size = new System.Drawing.Size(29, 22);
		_insertButton.Text = "Insert";
		//
		// _insertSeparator
		//
		_insertSeparator.Name = "_insertSeparator";
		_insertSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _undoButton
		//
		_undoButton.AccessibleName = "Undo";
		_undoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		_undoButton.Name = "_undoButton";
		_undoButton.Size = new System.Drawing.Size(23, 22);
		_undoButton.Text = "Undo";
		_undoButton.Click += UndoButtonClick;
		//
		// _redoButton
		//
		_redoButton.AccessibleName = "Redo";
		_redoButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		_redoButton.Name = "_redoButton";
		_redoButton.Size = new System.Drawing.Size(23, 22);
		_redoButton.Text = "Redo";
		_redoButton.Click += RedoButtonClick;
		//
		// _refreshSeparator
		//
		_refreshSeparator.Name = "_refreshSeparator";
		_refreshSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _refreshButton
		//
		_refreshButton.AccessibleName = "Refresh Preview";
		_refreshButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		_refreshButton.Name = "_refreshButton";
		_refreshButton.Size = new System.Drawing.Size(23, 22);
		_refreshButton.Text = "Refresh Preview";
		_refreshButton.ToolTipText = "Build the preview from the markup now";
		_refreshButton.Click += RefreshButtonClick;
		//
		// _statusStrip
		//
		_statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _caretLabel, _problemsLabel, _previewLabel });
		_statusStrip.Location = new System.Drawing.Point(0, 578);
		_statusStrip.Name = "_statusStrip";
		_statusStrip.Size = new System.Drawing.Size(960, 22);
		_statusStrip.SizingGrip = false;
		_statusStrip.TabIndex = 2;
		//
		// _caretLabel
		//
		_caretLabel.AccessibleName = "Caret Position";
		_caretLabel.Name = "_caretLabel";
		_caretLabel.Size = new System.Drawing.Size(58, 17);
		_caretLabel.Text = "Ln 1, Col 1";
		//
		// _problemsLabel
		//
		_problemsLabel.AccessibleName = "Problems";
		_problemsLabel.BorderSides = System.Windows.Forms.ToolStripStatusLabelBorderSides.Left;
		_problemsLabel.Name = "_problemsLabel";
		_problemsLabel.Size = new System.Drawing.Size(77, 17);
		_problemsLabel.Text = "No problems";
		//
		// _previewLabel
		//
		_previewLabel.AccessibleName = "Preview";
		_previewLabel.Name = "_previewLabel";
		_previewLabel.Size = new System.Drawing.Size(810, 17);
		_previewLabel.Spring = true;
		_previewLabel.Text = "No preview";
		_previewLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
		//
		// _mainSplit
		//
		_mainSplit.Dock = System.Windows.Forms.DockStyle.Fill;
		_mainSplit.Location = new System.Drawing.Point(0, 25);
		_mainSplit.Name = "_mainSplit";
		//
		// _mainSplit.Panel1
		//
		_mainSplit.Panel1.Controls.Add(_editorSplit);
		//
		// _mainSplit.Panel2
		//
		_mainSplit.Panel2.Controls.Add(_view);
		_mainSplit.Size = new System.Drawing.Size(960, 553);
		_mainSplit.SplitterDistance = 470;
		_mainSplit.TabIndex = 0;
		//
		// _editorSplit
		//
		_editorSplit.Dock = System.Windows.Forms.DockStyle.Fill;
		_editorSplit.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
		_editorSplit.Location = new System.Drawing.Point(0, 0);
		_editorSplit.Name = "_editorSplit";
		_editorSplit.Orientation = System.Windows.Forms.Orientation.Horizontal;
		//
		// _editorSplit.Panel1
		//
		_editorSplit.Panel1.Controls.Add(_editor);
		//
		// _editorSplit.Panel2
		//
		_editorSplit.Panel2.Controls.Add(_problemsList);
		_editorSplit.Size = new System.Drawing.Size(470, 553);
		_editorSplit.SplitterDistance = 420;
		_editorSplit.TabIndex = 0;
		//
		// _editor
		//
		_editor.AcceptsTab = true;
		_editor.DetectUrls = false;
		_editor.Dock = System.Windows.Forms.DockStyle.Fill;
		_editor.Font = new System.Drawing.Font("Consolas", 9.75F);
		_editor.HideSelection = false;
		_editor.Location = new System.Drawing.Point(0, 0);
		_editor.Name = "_editor";
		_editor.RichTextShortcutsEnabled = false;
		_editor.Size = new System.Drawing.Size(470, 420);
		_editor.TabIndex = 0;
		_editor.Text = "";
		_editor.WordWrap = false;
		_editor.SelectionChanged += EditorSelectionChanged;
		_editor.TextChanged += EditorTextChanged;
		_editor.KeyDown += EditorKeyDown;
		//
		// _problemsList
		//
		_problemsList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { _severityColumn, _lineColumn, _columnColumn, _messageColumn });
		_problemsList.Dock = System.Windows.Forms.DockStyle.Fill;
		_problemsList.FullRowSelect = true;
		_problemsList.HeaderStyle = System.Windows.Forms.ColumnHeaderStyle.Nonclickable;
		_problemsList.Location = new System.Drawing.Point(0, 0);
		_problemsList.MultiSelect = false;
		_problemsList.Name = "_problemsList";
		_problemsList.ShowItemToolTips = true;
		_problemsList.Size = new System.Drawing.Size(470, 129);
		_problemsList.TabIndex = 0;
		_problemsList.UseCompatibleStateImageBehavior = false;
		_problemsList.View = System.Windows.Forms.View.Details;
		_problemsList.ItemActivate += ProblemsListItemActivate;
		_problemsList.Resize += ProblemsListResize;
		//
		// _severityColumn
		//
		_severityColumn.Text = "Severity";
		_severityColumn.Width = 70;
		//
		// _lineColumn
		//
		_lineColumn.Text = "Line";
		_lineColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		_lineColumn.Width = 50;
		//
		// _columnColumn
		//
		_columnColumn.Text = "Column";
		_columnColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		//
		// _messageColumn
		//
		_messageColumn.Text = "Problem";
		_messageColumn.Width = 280;
		//
		// _view
		//
		_view.Dock = System.Windows.Forms.DockStyle.Fill;
		_view.Location = new System.Drawing.Point(0, 0);
		_view.Name = "_view";
		_view.Size = new System.Drawing.Size(486, 553);
		_view.TabIndex = 0;
		_view.EngineStateChanged += ViewEngineStateChanged;
		//
		// MarkupEditorBase
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_mainSplit);
		Controls.Add(_statusStrip);
		Controls.Add(_toolStrip);
		Name = "MarkupEditorBase";
		Size = new System.Drawing.Size(960, 600);
		_toolStrip.ResumeLayout(false);
		_toolStrip.PerformLayout();
		_statusStrip.ResumeLayout(false);
		_statusStrip.PerformLayout();
		_mainSplit.Panel1.ResumeLayout(false);
		_mainSplit.Panel2.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)_mainSplit).EndInit();
		_mainSplit.ResumeLayout(false);
		_editorSplit.Panel1.ResumeLayout(false);
		_editorSplit.Panel2.ResumeLayout(false);
		((System.ComponentModel.ISupportInitialize)_editorSplit).EndInit();
		_editorSplit.ResumeLayout(false);
		ResumeLayout(false);
		PerformLayout();
	}

	#endregion

	private System.Windows.Forms.ToolStrip _toolStrip;
	private System.Windows.Forms.ToolStripDropDownButton _insertButton;
	private System.Windows.Forms.ToolStripSeparator _insertSeparator;
	private System.Windows.Forms.ToolStripButton _undoButton;
	private System.Windows.Forms.ToolStripButton _redoButton;
	private System.Windows.Forms.ToolStripSeparator _refreshSeparator;
	private System.Windows.Forms.ToolStripButton _refreshButton;
	private System.Windows.Forms.StatusStrip _statusStrip;
	private System.Windows.Forms.ToolStripStatusLabel _caretLabel;
	private System.Windows.Forms.ToolStripStatusLabel _problemsLabel;
	private System.Windows.Forms.ToolStripStatusLabel _previewLabel;
	private System.Windows.Forms.SplitContainer _mainSplit;
	private System.Windows.Forms.SplitContainer _editorSplit;
	private System.Windows.Forms.RichTextBox _editor;
	private System.Windows.Forms.ListView _problemsList;
	private System.Windows.Forms.ColumnHeader _severityColumn;
	private System.Windows.Forms.ColumnHeader _lineColumn;
	private System.Windows.Forms.ColumnHeader _columnColumn;
	private System.Windows.Forms.ColumnHeader _messageColumn;
	private Sphere10.Framework.Windows.Forms.VisualRenderer.VisualRendererView _view;
}
