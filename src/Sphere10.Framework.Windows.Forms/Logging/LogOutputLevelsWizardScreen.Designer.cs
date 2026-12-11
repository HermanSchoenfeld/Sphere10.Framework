// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

partial class LogOutputLevelsWizardScreen {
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
		_debugCheckBox = new System.Windows.Forms.CheckBox();
		_infoCheckBox = new System.Windows.Forms.CheckBox();
		_warningCheckBox = new System.Windows.Forms.CheckBox();
		_errorCheckBox = new System.Windows.Forms.CheckBox();
		_groupBox.SuspendLayout();
		_layoutPanel.SuspendLayout();
		SuspendLayout();
		//
		// _groupBox
		//
		_groupBox.Controls.Add(_layoutPanel);
		_groupBox.Dock = System.Windows.Forms.DockStyle.Fill;
		_groupBox.Location = new System.Drawing.Point(0, 0);
		_groupBox.Name = "_groupBox";
		_groupBox.Padding = new System.Windows.Forms.Padding(10, 6, 10, 8);
		_groupBox.Size = new System.Drawing.Size(720, 150);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Log Levels";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_debugCheckBox, 0, 0);
		_layoutPanel.Controls.Add(_infoCheckBox, 0, 1);
		_layoutPanel.Controls.Add(_warningCheckBox, 0, 2);
		_layoutPanel.Controls.Add(_errorCheckBox, 0, 3);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 5;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(700, 120);
		_layoutPanel.TabIndex = 0;
		//
		// _debugCheckBox
		//
		_debugCheckBox.AutoSize = true;
		_debugCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
		_debugCheckBox.Name = "_debugCheckBox";
		_debugCheckBox.TabIndex = 0;
		_debugCheckBox.Text = "Debug";
		_actionToolTip.SetToolTip(_debugCheckBox, "Include debug messages in the selected output.");
		_debugCheckBox.UseVisualStyleBackColor = true;
		//
		// _infoCheckBox
		//
		_infoCheckBox.AutoSize = true;
		_infoCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
		_infoCheckBox.Name = "_infoCheckBox";
		_infoCheckBox.TabIndex = 1;
		_infoCheckBox.Text = "Information";
		_actionToolTip.SetToolTip(_infoCheckBox, "Include information messages in the selected output.");
		_infoCheckBox.UseVisualStyleBackColor = true;
		//
		// _warningCheckBox
		//
		_warningCheckBox.AutoSize = true;
		_warningCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
		_warningCheckBox.Name = "_warningCheckBox";
		_warningCheckBox.TabIndex = 2;
		_warningCheckBox.Text = "Warning";
		_actionToolTip.SetToolTip(_warningCheckBox, "Include warning messages in the selected output.");
		_warningCheckBox.UseVisualStyleBackColor = true;
		//
		// _errorCheckBox
		//
		_errorCheckBox.AutoSize = true;
		_errorCheckBox.Margin = new System.Windows.Forms.Padding(0);
		_errorCheckBox.Name = "_errorCheckBox";
		_errorCheckBox.TabIndex = 3;
		_errorCheckBox.Text = "Error";
		_actionToolTip.SetToolTip(_errorCheckBox, "Include error messages in the selected output.");
		_errorCheckBox.UseVisualStyleBackColor = true;
		//
		// LogOutputLevelsWizardScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "LogOutputLevelsWizardScreen";
		Size = new System.Drawing.Size(720, 150);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _actionToolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.CheckBox _debugCheckBox;
	private System.Windows.Forms.CheckBox _infoCheckBox;
	private System.Windows.Forms.CheckBox _warningCheckBox;
	private System.Windows.Forms.CheckBox _errorCheckBox;
}
