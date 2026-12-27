// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

partial class VisualRendererView {
	/// <summary>
	/// Required designer variable.
	/// </summary>
	private System.ComponentModel.IContainer components = null;

	/// <summary>
	/// Clean up any resources being used.
	/// </summary>
	/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
	protected override void Dispose(bool disposing) {
		if (disposing) {
			ReleaseEngine();
			components?.Dispose();
		}
		base.Dispose(disposing);
	}

	#region Component Designer generated code

	/// <summary>
	/// Required method for Designer support - do not modify
	/// the contents of this method with the code editor.
	/// </summary>
	private void InitializeComponent() {
		_browser = new Microsoft.Web.WebView2.WinForms.WebView2();
		_problemLabel = new System.Windows.Forms.Label();
		((System.ComponentModel.ISupportInitialize)_browser).BeginInit();
		SuspendLayout();
		//
		// _browser
		//
		_browser.AllowExternalDrop = false;
		_browser.CreationProperties = null;
		_browser.DefaultBackgroundColor = System.Drawing.Color.White;
		_browser.Dock = System.Windows.Forms.DockStyle.Fill;
		_browser.Location = new System.Drawing.Point(0, 0);
		_browser.Name = "_browser";
		_browser.Size = new System.Drawing.Size(640, 480);
		_browser.TabIndex = 0;
		_browser.ZoomFactor = 1D;
		_browser.ZoomFactorChanged += BrowserZoomFactorChanged;
		//
		// _problemLabel
		//
		_problemLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_problemLabel.Location = new System.Drawing.Point(0, 0);
		_problemLabel.Name = "_problemLabel";
		_problemLabel.Padding = new System.Windows.Forms.Padding(12);
		_problemLabel.Size = new System.Drawing.Size(640, 480);
		_problemLabel.TabIndex = 1;
		_problemLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		_problemLabel.Visible = false;
		//
		// VisualRendererView
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_browser);
		Controls.Add(_problemLabel);
		Name = "VisualRendererView";
		Size = new System.Drawing.Size(640, 480);
		((System.ComponentModel.ISupportInitialize)_browser).EndInit();
		ResumeLayout(false);
	}

	#endregion

	private Microsoft.Web.WebView2.WinForms.WebView2 _browser;
	private System.Windows.Forms.Label _problemLabel;
}
