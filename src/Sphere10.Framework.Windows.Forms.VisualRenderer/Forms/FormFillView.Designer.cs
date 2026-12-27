// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

partial class FormFillView {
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
		_form = new Sphere10.Framework.Windows.Forms.VisualRenderer.FormValuesView();
		SuspendLayout();
		//
		// _form
		//
		_form.Dock = System.Windows.Forms.DockStyle.Fill;
		_form.Location = new System.Drawing.Point(0, 0);
		_form.Name = "_form";
		_form.Size = new System.Drawing.Size(640, 480);
		_form.TabIndex = 0;
		//
		// FormFillView
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_form);
		Name = "FormFillView";
		Size = new System.Drawing.Size(640, 480);
		ResumeLayout(false);
	}

	#endregion

	private Sphere10.Framework.Windows.Forms.VisualRenderer.FormValuesView _form;
}
