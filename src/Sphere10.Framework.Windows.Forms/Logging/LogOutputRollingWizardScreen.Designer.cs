// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

partial class LogOutputRollingWizardScreen {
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
		_rollingCheckBox = new System.Windows.Forms.CheckBox();
		_maxFilesLabel = new System.Windows.Forms.Label();
		_maxFilesNumber = new System.Windows.Forms.NumericUpDown();
		_maxFileSizeLabel = new System.Windows.Forms.Label();
		_maxFileSizeNumber = new System.Windows.Forms.NumericUpDown();
		_retentionLabel = new System.Windows.Forms.Label();
		_groupBox.SuspendLayout();
		_layoutPanel.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)_maxFilesNumber).BeginInit();
		((System.ComponentModel.ISupportInitialize)_maxFileSizeNumber).BeginInit();
		SuspendLayout();
		//
		// _groupBox
		//
		_groupBox.Controls.Add(_layoutPanel);
		_groupBox.Dock = System.Windows.Forms.DockStyle.Fill;
		_groupBox.Location = new System.Drawing.Point(0, 0);
		_groupBox.Name = "_groupBox";
		_groupBox.Padding = new System.Windows.Forms.Padding(10, 6, 10, 8);
		_groupBox.Size = new System.Drawing.Size(720, 230);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "File Rolling";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_rollingCheckBox, 0, 0);
		_layoutPanel.Controls.Add(_maxFilesLabel, 0, 1);
		_layoutPanel.Controls.Add(_maxFilesNumber, 0, 2);
		_layoutPanel.Controls.Add(_maxFileSizeLabel, 0, 3);
		_layoutPanel.Controls.Add(_maxFileSizeNumber, 0, 4);
		_layoutPanel.Controls.Add(_retentionLabel, 0, 5);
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
		_layoutPanel.Size = new System.Drawing.Size(700, 200);
		_layoutPanel.TabIndex = 0;
		//
		// _rollingCheckBox
		//
		_rollingCheckBox.AutoSize = true;
		_rollingCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
		_rollingCheckBox.Name = "_rollingCheckBox";
		_rollingCheckBox.TabIndex = 0;
		_rollingCheckBox.Text = "Roll Log Files";
		_actionToolTip.SetToolTip(_rollingCheckBox, "Roll the log file when it reaches the selected size limit.");
		_rollingCheckBox.UseVisualStyleBackColor = true;
		_rollingCheckBox.CheckedChanged += RollingCheckedChanged;
		//
		// _maxFilesLabel
		//
		_maxFilesLabel.AutoSize = true;
		_maxFilesLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_maxFilesLabel.Name = "_maxFilesLabel";
		_maxFilesLabel.TabIndex = 1;
		_maxFilesLabel.Text = "Maximum Files (Including The Active File)";
		//
		// _maxFilesNumber
		//
		_maxFilesNumber.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
		_maxFilesNumber.Maximum = new decimal(new int[] { 9999, 0, 0, 0 });
		_maxFilesNumber.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
		_maxFilesNumber.Name = "_maxFilesNumber";
		_maxFilesNumber.Size = new System.Drawing.Size(150, 23);
		_maxFilesNumber.TabIndex = 2;
		_maxFilesNumber.ThousandsSeparator = true;
		_actionToolTip.SetToolTip(_maxFilesNumber, "Maximum number of retained log files, including the active file.");
		_maxFilesNumber.Value = new decimal(new int[] { RollingFileLogger.DefaultMaxFiles, 0, 0, 0 });
		//
		// _maxFileSizeLabel
		//
		_maxFileSizeLabel.AutoSize = true;
		_maxFileSizeLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_maxFileSizeLabel.Name = "_maxFileSizeLabel";
		_maxFileSizeLabel.TabIndex = 3;
		_maxFileSizeLabel.Text = "Maximum Encoded Bytes Per File";
		//
		// _maxFileSizeNumber
		//
		_maxFileSizeNumber.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
		_maxFileSizeNumber.Maximum = new decimal(new int[] { int.MaxValue, 0, 0, 0 });
		_maxFileSizeNumber.Minimum = new decimal(new int[] { 32, 0, 0, 0 });
		_maxFileSizeNumber.Name = "_maxFileSizeNumber";
		_maxFileSizeNumber.Size = new System.Drawing.Size(150, 23);
		_maxFileSizeNumber.TabIndex = 4;
		_maxFileSizeNumber.ThousandsSeparator = true;
		_actionToolTip.SetToolTip(_maxFileSizeNumber, "Maximum encoded size of each log file, line endings included. An oversized entry may be clipped.");
		_maxFileSizeNumber.Value = new decimal(new int[] { RollingFileLogger.DefaultMaxFileSizeB, 0, 0, 0 });
		//
		// _retentionLabel
		//
		_retentionLabel.AutoSize = true;
		_retentionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_retentionLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_retentionLabel.Margin = new System.Windows.Forms.Padding(0);
		_retentionLabel.Name = "_retentionLabel";
		_retentionLabel.TabIndex = 5;
		_retentionLabel.Text = "Rolling archives the active file at its byte limit and deletes the oldest archives it created. Unrelated files are kept.";
		//
		// LogOutputRollingWizardScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "LogOutputRollingWizardScreen";
		Size = new System.Drawing.Size(720, 230);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		((System.ComponentModel.ISupportInitialize)_maxFilesNumber).EndInit();
		((System.ComponentModel.ISupportInitialize)_maxFileSizeNumber).EndInit();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _actionToolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.CheckBox _rollingCheckBox;
	private System.Windows.Forms.Label _maxFilesLabel;
	private System.Windows.Forms.NumericUpDown _maxFilesNumber;
	private System.Windows.Forms.Label _maxFileSizeLabel;
	private System.Windows.Forms.NumericUpDown _maxFileSizeNumber;
	private System.Windows.Forms.Label _retentionLabel;
}
