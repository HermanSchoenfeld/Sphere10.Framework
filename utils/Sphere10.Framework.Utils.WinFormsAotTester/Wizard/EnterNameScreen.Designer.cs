// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Utils.WinFormsTester.Wizard;

partial class EnterNameScreen {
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
		_toolTip = new System.Windows.Forms.ToolTip(components);
		_groupBox = new System.Windows.Forms.GroupBox();
		_layoutPanel = new System.Windows.Forms.TableLayoutPanel();
		_nameLabel = new System.Windows.Forms.Label();
		_nameTextBox = new System.Windows.Forms.TextBox();
		_nameExplanationLabel = new System.Windows.Forms.Label();
		_confirmCheckBox = new System.Windows.Forms.CheckBox();
		_confirmExplanationLabel = new System.Windows.Forms.Label();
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
		_groupBox.Size = new System.Drawing.Size(640, 140);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Name";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_nameLabel, 0, 0);
		_layoutPanel.Controls.Add(_nameTextBox, 0, 1);
		_layoutPanel.Controls.Add(_nameExplanationLabel, 0, 2);
		_layoutPanel.Controls.Add(_confirmCheckBox, 0, 3);
		_layoutPanel.Controls.Add(_confirmExplanationLabel, 0, 4);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 6;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(620, 110);
		_layoutPanel.TabIndex = 0;
		//
		// _nameLabel
		//
		_nameLabel.AutoSize = true;
		_nameLabel.Location = new System.Drawing.Point(0, 0);
		_nameLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_nameLabel.Name = "_nameLabel";
		_nameLabel.Size = new System.Drawing.Size(61, 15);
		_nameLabel.TabIndex = 0;
		_nameLabel.Text = "Your Name";
		//
		// _nameTextBox
		//
		_nameTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_nameTextBox.Location = new System.Drawing.Point(0, 18);
		_nameTextBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
		_nameTextBox.MaxLength = 120;
		_nameTextBox.Name = "_nameTextBox";
		_nameTextBox.PlaceholderText = "For example, Alex Morgan";
		_nameTextBox.Size = new System.Drawing.Size(620, 23);
		_nameTextBox.TabIndex = 1;
		//
		// _nameExplanationLabel
		//
		_nameExplanationLabel.AutoSize = true;
		_nameExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_nameExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_nameExplanationLabel.Location = new System.Drawing.Point(0, 45);
		_nameExplanationLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
		_nameExplanationLabel.Name = "_nameExplanationLabel";
		_nameExplanationLabel.Size = new System.Drawing.Size(620, 15);
		_nameExplanationLabel.TabIndex = 2;
		_nameExplanationLabel.Text = "The review step and the finish message show this name, trimmed of spaces.";
		//
		// _confirmCheckBox
		//
		_confirmCheckBox.AutoSize = true;
		_confirmCheckBox.Location = new System.Drawing.Point(0, 72);
		_confirmCheckBox.Margin = new System.Windows.Forms.Padding(0, 0, 0, 3);
		_confirmCheckBox.Name = "_confirmCheckBox";
		_confirmCheckBox.Size = new System.Drawing.Size(338, 19);
		_confirmCheckBox.TabIndex = 3;
		_confirmCheckBox.Text = "I confirm that this is the name to use in the demonstration.";
		_toolTip.SetToolTip(_confirmCheckBox, "Next refuses this step until the box is checked.");
		_confirmCheckBox.UseVisualStyleBackColor = true;
		//
		// _confirmExplanationLabel
		//
		_confirmExplanationLabel.AutoSize = true;
		_confirmExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_confirmExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_confirmExplanationLabel.Location = new System.Drawing.Point(18, 94);
		_confirmExplanationLabel.Margin = new System.Windows.Forms.Padding(18, 0, 0, 0);
		_confirmExplanationLabel.Name = "_confirmExplanationLabel";
		_confirmExplanationLabel.Size = new System.Drawing.Size(602, 15);
		_confirmExplanationLabel.TabIndex = 4;
		_confirmExplanationLabel.Text = "Next lists every problem on this step and keeps your input until you fix it.";
		//
		// EnterNameScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "EnterNameScreen";
		Size = new System.Drawing.Size(640, 140);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _toolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.Label _nameLabel;
	private System.Windows.Forms.TextBox _nameTextBox;
	private System.Windows.Forms.Label _nameExplanationLabel;
	private System.Windows.Forms.CheckBox _confirmCheckBox;
	private System.Windows.Forms.Label _confirmExplanationLabel;
}
