// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Utils.WinFormsTester.Wizard;

partial class CantGoBackScreen {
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
		_forwardOnlyLabel = new System.Windows.Forms.Label();
		_forwardOnlyExplanationLabel = new System.Windows.Forms.Label();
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
		_groupBox.Size = new System.Drawing.Size(640, 64);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "No Going Back";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 1;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_forwardOnlyLabel, 0, 0);
		_layoutPanel.Controls.Add(_forwardOnlyExplanationLabel, 0, 1);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 3;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(620, 34);
		_layoutPanel.TabIndex = 0;
		//
		// _forwardOnlyLabel
		//
		_forwardOnlyLabel.AutoSize = true;
		_forwardOnlyLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_forwardOnlyLabel.Location = new System.Drawing.Point(0, 0);
		_forwardOnlyLabel.Margin = new System.Windows.Forms.Padding(0);
		_forwardOnlyLabel.Name = "_forwardOnlyLabel";
		_forwardOnlyLabel.Size = new System.Drawing.Size(620, 15);
		_forwardOnlyLabel.TabIndex = 0;
		_forwardOnlyLabel.Text = "This step hides Previous, so the name and age cannot be changed from here on.";
		//
		// _forwardOnlyExplanationLabel
		//
		_forwardOnlyExplanationLabel.AutoSize = true;
		_forwardOnlyExplanationLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_forwardOnlyExplanationLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_forwardOnlyExplanationLabel.Location = new System.Drawing.Point(0, 19);
		_forwardOnlyExplanationLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
		_forwardOnlyExplanationLabel.Name = "_forwardOnlyExplanationLabel";
		_forwardOnlyExplanationLabel.Size = new System.Drawing.Size(620, 15);
		_forwardOnlyExplanationLabel.TabIndex = 1;
		_forwardOnlyExplanationLabel.Text = "The wizard keeps both values and the review shows them. Cancel discards the session.";
		//
		// CantGoBackScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "CantGoBackScreen";
		Size = new System.Drawing.Size(640, 64);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.Label _forwardOnlyLabel;
	private System.Windows.Forms.Label _forwardOnlyExplanationLabel;
}
