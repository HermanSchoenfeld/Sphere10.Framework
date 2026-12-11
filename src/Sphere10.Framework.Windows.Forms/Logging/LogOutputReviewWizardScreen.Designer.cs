// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

partial class LogOutputReviewWizardScreen {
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
		_detailsTextBox = new System.Windows.Forms.TextBox();
		_rememberAfterCloseCheckBox = new System.Windows.Forms.CheckBox();
		_rememberExplanationLabel = new System.Windows.Forms.Label();
		_finishExplanationLabel = new System.Windows.Forms.Label();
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
		_groupBox.Size = new System.Drawing.Size(720, 280);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Review Logging Output";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_detailsTextBox, 0, 0);
		_layoutPanel.Controls.Add(_rememberAfterCloseCheckBox, 0, 1);
		_layoutPanel.Controls.Add(_rememberExplanationLabel, 0, 2);
		_layoutPanel.Controls.Add(_finishExplanationLabel, 0, 3);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 4;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.Size = new System.Drawing.Size(700, 250);
		_layoutPanel.TabIndex = 0;
		//
		// _detailsTextBox
		//
		_detailsTextBox.Dock = System.Windows.Forms.DockStyle.Fill;
		_detailsTextBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
		_detailsTextBox.Multiline = true;
		_detailsTextBox.Name = "_detailsTextBox";
		_detailsTextBox.ReadOnly = true;
		_detailsTextBox.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
		_detailsTextBox.Size = new System.Drawing.Size(700, 150);
		_detailsTextBox.TabIndex = 0;
		//
		// _rememberAfterCloseCheckBox
		//
		_rememberAfterCloseCheckBox.AutoSize = true;
		_rememberAfterCloseCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_rememberAfterCloseCheckBox.Name = "_rememberAfterCloseCheckBox";
		_rememberAfterCloseCheckBox.TabIndex = 1;
		_rememberAfterCloseCheckBox.Text = "Remember After Close";
		_actionToolTip.SetToolTip(_rememberAfterCloseCheckBox, "Save this output configuration and enabled choice for this control.");
		_rememberAfterCloseCheckBox.UseVisualStyleBackColor = true;
		_rememberAfterCloseCheckBox.CheckedChanged += RememberAfterCloseChanged;
		//
		// _rememberExplanationLabel
		//
		_rememberExplanationLabel.AutoSize = true;
		_rememberExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_rememberExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_rememberExplanationLabel.Margin = new System.Windows.Forms.Padding(18, 0, 0, 10);
		_rememberExplanationLabel.Name = "_rememberExplanationLabel";
		_rememberExplanationLabel.TabIndex = 2;
		_rememberExplanationLabel.Text = "Restore this output and its on/off choice the next time this screen opens.";
		//
		// _finishExplanationLabel
		//
		_finishExplanationLabel.AutoSize = true;
		_finishExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_finishExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_finishExplanationLabel.Margin = new System.Windows.Forms.Padding(0);
		_finishExplanationLabel.Name = "_finishExplanationLabel";
		_finishExplanationLabel.TabIndex = 3;
		_finishExplanationLabel.Text = "Finish opens the selected output. Cancel leaves the current output unchanged. Use Previous to change any option.";
		//
		// LogOutputReviewWizardScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "LogOutputReviewWizardScreen";
		Size = new System.Drawing.Size(720, 280);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _actionToolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.TextBox _detailsTextBox;
	private System.Windows.Forms.CheckBox _rememberAfterCloseCheckBox;
	private System.Windows.Forms.Label _rememberExplanationLabel;
	private System.Windows.Forms.Label _finishExplanationLabel;
}
