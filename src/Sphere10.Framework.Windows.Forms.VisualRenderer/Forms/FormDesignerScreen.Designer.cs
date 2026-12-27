// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

partial class FormDesignerScreen {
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
			ReleaseDesigner();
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
		_toolBar = new System.Windows.Forms.ToolStrip();
		_saveButton = new System.Windows.Forms.ToolStripButton();
		_revertButton = new System.Windows.Forms.ToolStripButton();
		_saveSeparator = new System.Windows.Forms.ToolStripSeparator();
		_insertButton = new System.Windows.Forms.ToolStripDropDownButton();
		_undoButton = new System.Windows.Forms.ToolStripButton();
		_redoButton = new System.Windows.Forms.ToolStripButton();
		_editSeparator = new System.Windows.Forms.ToolStripSeparator();
		_refreshPreviewButton = new System.Windows.Forms.ToolStripButton();
		_printPreviewButton = new System.Windows.Forms.ToolStripButton();
		_designerPanel = new System.Windows.Forms.Panel();
		_statusLine = new Sphere10.Framework.Windows.Forms.ScreenStatusLine();
		_toolBar.SuspendLayout();
		SuspendLayout();
		//
		// _toolBar
		//
		_toolBar.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
		_toolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _saveButton, _revertButton, _saveSeparator, _insertButton, _undoButton, _redoButton, _editSeparator, _refreshPreviewButton, _printPreviewButton });
		_toolBar.Location = new System.Drawing.Point(0, 0);
		_toolBar.Name = "_toolBar";
		_toolBar.Size = new System.Drawing.Size(998, 25);
		_toolBar.TabIndex = 0;
		//
		// _saveButton
		//
		_saveButton.Enabled = false;
		_saveButton.Name = "_saveButton";
		_saveButton.Size = new System.Drawing.Size(35, 22);
		_saveButton.Text = "Save";
		_saveButton.ToolTipText = "Requires a change";
		_saveButton.Click += SaveButton_Click;
		//
		// _revertButton
		//
		_revertButton.Enabled = false;
		_revertButton.Name = "_revertButton";
		_revertButton.Size = new System.Drawing.Size(44, 22);
		_revertButton.Text = "Revert";
		_revertButton.ToolTipText = "Requires a change";
		_revertButton.Click += RevertButton_Click;
		//
		// _saveSeparator
		//
		_saveSeparator.Name = "_saveSeparator";
		_saveSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _insertButton
		//
		_insertButton.Name = "_insertButton";
		_insertButton.Size = new System.Drawing.Size(49, 22);
		_insertButton.Text = "Insert";
		_insertButton.ToolTipText = "Insert a field of a kind at the caret";
		//
		// _undoButton
		//
		_undoButton.Enabled = false;
		_undoButton.Name = "_undoButton";
		_undoButton.Size = new System.Drawing.Size(40, 22);
		_undoButton.Text = "Undo";
		_undoButton.ToolTipText = "Requires a change of the text to undo";
		_undoButton.Click += UndoButton_Click;
		//
		// _redoButton
		//
		_redoButton.Enabled = false;
		_redoButton.Name = "_redoButton";
		_redoButton.Size = new System.Drawing.Size(38, 22);
		_redoButton.Text = "Redo";
		_redoButton.ToolTipText = "Requires an undone change of the text";
		_redoButton.Click += RedoButton_Click;
		//
		// _editSeparator
		//
		_editSeparator.Name = "_editSeparator";
		_editSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _refreshPreviewButton
		//
		_refreshPreviewButton.Name = "_refreshPreviewButton";
		_refreshPreviewButton.Size = new System.Drawing.Size(94, 22);
		_refreshPreviewButton.Text = "Refresh Preview";
		_refreshPreviewButton.ToolTipText = "Draw the preview from the text as it is now";
		_refreshPreviewButton.Click += RefreshPreviewButton_Click;
		//
		// _printPreviewButton
		//
		_printPreviewButton.Name = "_printPreviewButton";
		_printPreviewButton.Size = new System.Drawing.Size(80, 22);
		_printPreviewButton.Text = "Print Preview";
		_printPreviewButton.ToolTipText = "Show the form as it will print";
		_printPreviewButton.Click += PrintPreviewButton_Click;
		//
		// _designerPanel
		//
		_designerPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_designerPanel.Location = new System.Drawing.Point(0, 25);
		_designerPanel.Name = "_designerPanel";
		_designerPanel.Size = new System.Drawing.Size(998, 669);
		_designerPanel.TabIndex = 1;
		//
		// _statusLine
		//
		_statusLine.Location = new System.Drawing.Point(0, 694);
		_statusLine.Name = "_statusLine";
		_statusLine.Size = new System.Drawing.Size(998, 27);
		_statusLine.TabIndex = 2;
		//
		// FormDesignerScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_designerPanel);
		Controls.Add(_statusLine);
		Controls.Add(_toolBar);
		Name = "FormDesignerScreen";
		ScreenToolBar = _toolBar;
		Size = new System.Drawing.Size(998, 721);
		StatusLine = _statusLine;
		_toolBar.ResumeLayout(false);
		_toolBar.PerformLayout();
		ResumeLayout(false);
		PerformLayout();
	}

	#endregion

	private System.Windows.Forms.ToolStrip _toolBar;
	private System.Windows.Forms.ToolStripButton _saveButton;
	private System.Windows.Forms.ToolStripButton _revertButton;
	private System.Windows.Forms.ToolStripSeparator _saveSeparator;
	private System.Windows.Forms.ToolStripDropDownButton _insertButton;
	private System.Windows.Forms.ToolStripButton _undoButton;
	private System.Windows.Forms.ToolStripButton _redoButton;
	private System.Windows.Forms.ToolStripSeparator _editSeparator;
	private System.Windows.Forms.ToolStripButton _refreshPreviewButton;
	private System.Windows.Forms.ToolStripButton _printPreviewButton;
	private System.Windows.Forms.Panel _designerPanel;
	private Sphere10.Framework.Windows.Forms.ScreenStatusLine _statusLine;
}
