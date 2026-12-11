// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Utils.WinFormsTester.Wizard;

partial class ConfirmScreen {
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
		_nameCaptionLabel = new System.Windows.Forms.Label();
		_nameValueLabel = new System.Windows.Forms.Label();
		_ageCaptionLabel = new System.Windows.Forms.Label();
		_ageValueLabel = new System.Windows.Forms.Label();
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
		_groupBox.Size = new System.Drawing.Size(640, 90);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Review";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 2;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_nameCaptionLabel, 0, 0);
		_layoutPanel.Controls.Add(_nameValueLabel, 1, 0);
		_layoutPanel.Controls.Add(_ageCaptionLabel, 0, 1);
		_layoutPanel.Controls.Add(_ageValueLabel, 1, 1);
		_layoutPanel.Controls.Add(_finishExplanationLabel, 0, 2);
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
		// _nameCaptionLabel
		//
		_nameCaptionLabel.AutoSize = true;
		_nameCaptionLabel.Location = new System.Drawing.Point(0, 0);
		_nameCaptionLabel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 3);
		_nameCaptionLabel.Name = "_nameCaptionLabel";
		_nameCaptionLabel.Size = new System.Drawing.Size(42, 15);
		_nameCaptionLabel.TabIndex = 0;
		_nameCaptionLabel.Text = "Name:";
		//
		// _nameValueLabel
		//
		_nameValueLabel.AutoSize = true;
		_nameValueLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_nameValueLabel.Location = new System.Drawing.Point(48, 0);
		_nameValueLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_nameValueLabel.Name = "_nameValueLabel";
		_nameValueLabel.Size = new System.Drawing.Size(572, 15);
		_nameValueLabel.TabIndex = 1;
		_nameValueLabel.Text = "Alex Morgan";
		//
		// _ageCaptionLabel
		//
		_ageCaptionLabel.AutoSize = true;
		_ageCaptionLabel.Location = new System.Drawing.Point(0, 18);
		_ageCaptionLabel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 3);
		_ageCaptionLabel.Name = "_ageCaptionLabel";
		_ageCaptionLabel.Size = new System.Drawing.Size(31, 15);
		_ageCaptionLabel.TabIndex = 2;
		_ageCaptionLabel.Text = "Age:";
		//
		// _ageValueLabel
		//
		_ageValueLabel.AutoSize = true;
		_ageValueLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_ageValueLabel.Location = new System.Drawing.Point(48, 18);
		_ageValueLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_ageValueLabel.Name = "_ageValueLabel";
		_ageValueLabel.Size = new System.Drawing.Size(572, 15);
		_ageValueLabel.TabIndex = 3;
		_ageValueLabel.Text = "34";
		//
		// _finishExplanationLabel
		//
		_finishExplanationLabel.AutoSize = true;
		_layoutPanel.SetColumnSpan(_finishExplanationLabel, 2);
		_finishExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_finishExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_finishExplanationLabel.Location = new System.Drawing.Point(0, 45);
		_finishExplanationLabel.Margin = new System.Windows.Forms.Padding(0, 9, 0, 0);
		_finishExplanationLabel.Name = "_finishExplanationLabel";
		_finishExplanationLabel.Size = new System.Drawing.Size(620, 15);
		_finishExplanationLabel.TabIndex = 4;
		_finishExplanationLabel.Text = "Finish passes these values to the completion action. Cancel discards them.";
		//
		// ConfirmScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "ConfirmScreen";
		Size = new System.Drawing.Size(640, 90);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.Label _nameCaptionLabel;
	private System.Windows.Forms.Label _nameValueLabel;
	private System.Windows.Forms.Label _ageCaptionLabel;
	private System.Windows.Forms.Label _ageValueLabel;
	private System.Windows.Forms.Label _finishExplanationLabel;
}
