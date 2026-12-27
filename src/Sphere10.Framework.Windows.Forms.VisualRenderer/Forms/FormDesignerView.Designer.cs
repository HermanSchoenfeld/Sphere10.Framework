// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

partial class FormDesignerView {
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
		_detailsPanel = new System.Windows.Forms.Panel();
		_nameLabel = new System.Windows.Forms.Label();
		_nameTextBox = new System.Windows.Forms.TextBox();
		_descriptionLabel = new System.Windows.Forms.Label();
		_descriptionTextBox = new System.Windows.Forms.TextBox();
		_editorPanel = new System.Windows.Forms.Panel();
		_detailsPanel.SuspendLayout();
		SuspendLayout();
		//
		// _detailsPanel
		//
		_detailsPanel.Controls.Add(_nameLabel);
		_detailsPanel.Controls.Add(_nameTextBox);
		_detailsPanel.Controls.Add(_descriptionLabel);
		_detailsPanel.Controls.Add(_descriptionTextBox);
		_detailsPanel.Dock = System.Windows.Forms.DockStyle.Top;
		_detailsPanel.Location = new System.Drawing.Point(0, 0);
		_detailsPanel.Name = "_detailsPanel";
		_detailsPanel.Size = new System.Drawing.Size(998, 51);
		_detailsPanel.TabIndex = 0;
		//
		// _nameLabel
		//
		_nameLabel.AutoSize = true;
		_nameLabel.Location = new System.Drawing.Point(-2, 4);
		_nameLabel.Name = "_nameLabel";
		_nameLabel.Size = new System.Drawing.Size(39, 15);
		_nameLabel.TabIndex = 0;
		_nameLabel.Text = "Name";
		//
		// _nameTextBox
		//
		_nameTextBox.Location = new System.Drawing.Point(0, 22);
		_nameTextBox.Name = "_nameTextBox";
		_nameTextBox.Size = new System.Drawing.Size(300, 23);
		_nameTextBox.TabIndex = 1;
		_nameTextBox.TextChanged += DetailTextBox_TextChanged;
		//
		// _descriptionLabel
		//
		_descriptionLabel.AutoSize = true;
		_descriptionLabel.Location = new System.Drawing.Point(304, 4);
		_descriptionLabel.Name = "_descriptionLabel";
		_descriptionLabel.Size = new System.Drawing.Size(67, 15);
		_descriptionLabel.TabIndex = 2;
		_descriptionLabel.Text = "Description";
		//
		// _descriptionTextBox
		//
		_descriptionTextBox.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_descriptionTextBox.Location = new System.Drawing.Point(306, 22);
		_descriptionTextBox.Name = "_descriptionTextBox";
		_descriptionTextBox.Size = new System.Drawing.Size(692, 23);
		_descriptionTextBox.TabIndex = 3;
		_descriptionTextBox.TextChanged += DetailTextBox_TextChanged;
		//
		// _editorPanel
		//
		_editorPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_editorPanel.Location = new System.Drawing.Point(0, 51);
		_editorPanel.Name = "_editorPanel";
		_editorPanel.Size = new System.Drawing.Size(998, 564);
		_editorPanel.TabIndex = 1;
		//
		// FormDesignerView
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_editorPanel);
		Controls.Add(_detailsPanel);
		Name = "FormDesignerView";
		Size = new System.Drawing.Size(998, 615);
		_detailsPanel.ResumeLayout(false);
		_detailsPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.Panel _detailsPanel;
	private System.Windows.Forms.Label _nameLabel;
	private System.Windows.Forms.TextBox _nameTextBox;
	private System.Windows.Forms.Label _descriptionLabel;
	private System.Windows.Forms.TextBox _descriptionTextBox;
	private System.Windows.Forms.Panel _editorPanel;
}
