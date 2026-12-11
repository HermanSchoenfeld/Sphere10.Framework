// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Utils.WinFormsTester.Wizard;

partial class EnterAgeScreen {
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
		_groupBox = new System.Windows.Forms.GroupBox();
		_layoutPanel = new System.Windows.Forms.TableLayoutPanel();
		_ageLabel = new System.Windows.Forms.Label();
		_ageTextBox = new System.Windows.Forms.TextBox();
		_ageExplanationLabel = new System.Windows.Forms.Label();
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
		_groupBox.Size = new System.Drawing.Size(640, 90);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Age";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_ageLabel, 0, 0);
		_layoutPanel.Controls.Add(_ageTextBox, 0, 1);
		_layoutPanel.Controls.Add(_ageExplanationLabel, 0, 2);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 4;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(620, 60);
		_layoutPanel.TabIndex = 0;
		//
		// _ageLabel
		//
		_ageLabel.AutoSize = true;
		_ageLabel.Location = new System.Drawing.Point(0, 0);
		_ageLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_ageLabel.Name = "_ageLabel";
		_ageLabel.Size = new System.Drawing.Size(72, 15);
		_ageLabel.TabIndex = 0;
		_ageLabel.Text = "Age In Years";
		//
		// _ageTextBox
		//
		_ageTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left;
		_ageTextBox.Location = new System.Drawing.Point(0, 18);
		_ageTextBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
		_ageTextBox.MaxLength = 10;
		_ageTextBox.Name = "_ageTextBox";
		_ageTextBox.PlaceholderText = "For example, 34";
		_ageTextBox.Size = new System.Drawing.Size(160, 23);
		_ageTextBox.TabIndex = 1;
		//
		// _ageExplanationLabel
		//
		_ageExplanationLabel.AutoSize = true;
		_ageExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_ageExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_ageExplanationLabel.Location = new System.Drawing.Point(0, 45);
		_ageExplanationLabel.Margin = new System.Windows.Forms.Padding(0);
		_ageExplanationLabel.Name = "_ageExplanationLabel";
		_ageExplanationLabel.Size = new System.Drawing.Size(620, 15);
		_ageExplanationLabel.TabIndex = 2;
		_ageExplanationLabel.Text = "A whole number, 0 or more. Previous returns to your name; Next keeps this age.";
		//
		// EnterAgeScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "EnterAgeScreen";
		Size = new System.Drawing.Size(640, 90);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.Label _ageLabel;
	private System.Windows.Forms.TextBox _ageTextBox;
	private System.Windows.Forms.Label _ageExplanationLabel;
}
