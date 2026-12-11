// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

partial class LogOutputFileWizardScreen {
	/// <summary>
	/// Required designer variable.
	/// </summary>
	private System.ComponentModel.IContainer components = null;

	/// <summary>
	/// Clean up any resources being used.
	/// </summary>
	/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
	protected override void Dispose(bool disposing) {
		if (disposing && (components != null)) {
			components.Dispose();
		}
		base.Dispose(disposing);
	}

	#region Component Designer generated code

	/// <summary>
	/// Required method for Designer support - do not modify
	/// the contents of this method with the code editor.
	/// </summary>
	private void InitializeComponent() {
		components = new System.ComponentModel.Container();
		_actionToolTip = new System.Windows.Forms.ToolTip(components);
		_groupBox = new System.Windows.Forms.GroupBox();
		_layoutPanel = new System.Windows.Forms.TableLayoutPanel();
		_fileLabel = new System.Windows.Forms.Label();
		_fileSelector = new PathSelectorControl();
		_appendExplanationLabel = new System.Windows.Forms.Label();
		_encodingLabel = new System.Windows.Forms.Label();
		_encodingPanel = new System.Windows.Forms.FlowLayoutPanel();
		_utf8RadioButton = new System.Windows.Forms.RadioButton();
		_utf16RadioButton = new System.Windows.Forms.RadioButton();
		_asciiRadioButton = new System.Windows.Forms.RadioButton();
		_encodingExplanationLabel = new System.Windows.Forms.Label();
		_groupBox.SuspendLayout();
		_layoutPanel.SuspendLayout();
		_encodingPanel.SuspendLayout();
		SuspendLayout();
		//
		// _groupBox
		//
		_groupBox.Controls.Add(_layoutPanel);
		_groupBox.Dock = System.Windows.Forms.DockStyle.Fill;
		_groupBox.Location = new System.Drawing.Point(0, 0);
		_groupBox.Name = "_groupBox";
		_groupBox.Padding = new System.Windows.Forms.Padding(10, 6, 10, 8);
		_groupBox.Size = new System.Drawing.Size(720, 220);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Log File";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_fileLabel, 0, 0);
		_layoutPanel.Controls.Add(_fileSelector, 0, 1);
		_layoutPanel.Controls.Add(_appendExplanationLabel, 0, 2);
		_layoutPanel.Controls.Add(_encodingLabel, 0, 3);
		_layoutPanel.Controls.Add(_encodingPanel, 0, 4);
		_layoutPanel.Controls.Add(_encodingExplanationLabel, 0, 5);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 7;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(700, 190);
		_layoutPanel.TabIndex = 0;
		//
		// _fileLabel
		//
		_fileLabel.AutoSize = true;
		_fileLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_fileLabel.Name = "_fileLabel";
		_fileLabel.TabIndex = 0;
		_fileLabel.Text = "File Path";
		//
		// _fileSelector
		//
		_fileSelector.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_fileSelector.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
		_fileSelector.Mode = PathSelectionMode.SaveFile;
		_fileSelector.Name = "_fileSelector";
		_fileSelector.OverwritePrompt = false;
		_fileSelector.Size = new System.Drawing.Size(700, 30);
		_fileSelector.TabIndex = 1;
		_actionToolTip.SetToolTip(_fileSelector, "Choose the log file. Output opens only after you finish the wizard.");
		//
		// _appendExplanationLabel
		//
		_appendExplanationLabel.AutoSize = true;
		_appendExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_appendExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_appendExplanationLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
		_appendExplanationLabel.Name = "_appendExplanationLabel";
		_appendExplanationLabel.TabIndex = 2;
		_appendExplanationLabel.Text = "An existing file is appended to, never replaced. The file opens only when you finish.";
		//
		// _encodingLabel
		//
		_encodingLabel.AutoSize = true;
		_encodingLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_encodingLabel.Name = "_encodingLabel";
		_encodingLabel.TabIndex = 3;
		_encodingLabel.Text = "Encoding";
		//
		// _encodingPanel
		//
		_encodingPanel.AutoSize = true;
		_encodingPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		_encodingPanel.Controls.Add(_utf8RadioButton);
		_encodingPanel.Controls.Add(_utf16RadioButton);
		_encodingPanel.Controls.Add(_asciiRadioButton);
		_encodingPanel.Margin = new System.Windows.Forms.Padding(0);
		_encodingPanel.Name = "_encodingPanel";
		_encodingPanel.TabIndex = 4;
		_encodingPanel.WrapContents = false;
		//
		// _utf8RadioButton
		//
		_utf8RadioButton.AutoSize = true;
		_utf8RadioButton.Checked = true;
		_utf8RadioButton.Margin = new System.Windows.Forms.Padding(0, 0, 18, 0);
		_utf8RadioButton.Name = "_utf8RadioButton";
		_utf8RadioButton.TabIndex = 0;
		_utf8RadioButton.TabStop = true;
		_utf8RadioButton.Text = "UTF-8";
		_actionToolTip.SetToolTip(_utf8RadioButton, "Write the file as UTF-8 without a byte-order mark.");
		_utf8RadioButton.UseVisualStyleBackColor = true;
		//
		// _utf16RadioButton
		//
		_utf16RadioButton.AutoSize = true;
		_utf16RadioButton.Margin = new System.Windows.Forms.Padding(0, 0, 18, 0);
		_utf16RadioButton.Name = "_utf16RadioButton";
		_utf16RadioButton.TabIndex = 1;
		_utf16RadioButton.Text = "UTF-16";
		_actionToolTip.SetToolTip(_utf16RadioButton, "Write the file as little-endian UTF-16.");
		_utf16RadioButton.UseVisualStyleBackColor = true;
		//
		// _asciiRadioButton
		//
		_asciiRadioButton.AutoSize = true;
		_asciiRadioButton.Margin = new System.Windows.Forms.Padding(0);
		_asciiRadioButton.Name = "_asciiRadioButton";
		_asciiRadioButton.TabIndex = 2;
		_asciiRadioButton.Text = "ASCII";
		_actionToolTip.SetToolTip(_asciiRadioButton, "Write the file as 7-bit ASCII.");
		_asciiRadioButton.UseVisualStyleBackColor = true;
		//
		// _encodingExplanationLabel
		//
		_encodingExplanationLabel.AutoSize = true;
		_encodingExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_encodingExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_encodingExplanationLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
		_encodingExplanationLabel.Name = "_encodingExplanationLabel";
		_encodingExplanationLabel.TabIndex = 5;
		_encodingExplanationLabel.Text = "UTF-8 has no byte-order mark. The encoding applies when the file is opened.";
		//
		// LogOutputFileWizardScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "LogOutputFileWizardScreen";
		Size = new System.Drawing.Size(720, 220);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		_encodingPanel.ResumeLayout(false);
		_encodingPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _actionToolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.Label _fileLabel;
	private PathSelectorControl _fileSelector;
	private System.Windows.Forms.Label _appendExplanationLabel;
	private System.Windows.Forms.Label _encodingLabel;
	private System.Windows.Forms.FlowLayoutPanel _encodingPanel;
	private System.Windows.Forms.RadioButton _utf8RadioButton;
	private System.Windows.Forms.RadioButton _utf16RadioButton;
	private System.Windows.Forms.RadioButton _asciiRadioButton;
	private System.Windows.Forms.Label _encodingExplanationLabel;
}
