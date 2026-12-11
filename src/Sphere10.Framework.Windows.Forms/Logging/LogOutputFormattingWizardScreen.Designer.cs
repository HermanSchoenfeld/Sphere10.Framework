// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

partial class LogOutputFormattingWizardScreen {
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
		_timestampCheckBox = new System.Windows.Forms.CheckBox();
		_exceptionDetailsCheckBox = new System.Windows.Forms.CheckBox();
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
		_groupBox.Size = new System.Drawing.Size(720, 100);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Message Format";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_timestampCheckBox, 0, 0);
		_layoutPanel.Controls.Add(_exceptionDetailsCheckBox, 0, 1);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 3;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(700, 70);
		_layoutPanel.TabIndex = 0;
		//
		// _timestampCheckBox
		//
		_timestampCheckBox.AutoSize = true;
		_timestampCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
		_timestampCheckBox.Name = "_timestampCheckBox";
		_timestampCheckBox.TabIndex = 0;
		_timestampCheckBox.Text = "Include Timestamp (Local Time, Milliseconds And UTC Offset)";
		_actionToolTip.SetToolTip(_timestampCheckBox, "Include timestamps in logged messages.");
		_timestampCheckBox.UseVisualStyleBackColor = true;
		//
		// _exceptionDetailsCheckBox
		//
		_exceptionDetailsCheckBox.AutoSize = true;
		_exceptionDetailsCheckBox.Margin = new System.Windows.Forms.Padding(0);
		_exceptionDetailsCheckBox.Name = "_exceptionDetailsCheckBox";
		_exceptionDetailsCheckBox.TabIndex = 1;
		_exceptionDetailsCheckBox.Text = "Include Exception Details And Stack Traces";
		_actionToolTip.SetToolTip(_exceptionDetailsCheckBox, "Include exception details when logging exceptions.");
		_exceptionDetailsCheckBox.UseVisualStyleBackColor = true;
		//
		// LogOutputFormattingWizardScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "LogOutputFormattingWizardScreen";
		Size = new System.Drawing.Size(720, 100);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _actionToolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.CheckBox _timestampCheckBox;
	private System.Windows.Forms.CheckBox _exceptionDetailsCheckBox;
}
