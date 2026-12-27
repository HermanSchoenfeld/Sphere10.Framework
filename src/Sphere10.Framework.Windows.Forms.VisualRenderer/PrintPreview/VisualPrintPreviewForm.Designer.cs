// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms.VisualRenderer;

partial class VisualPrintPreviewForm {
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
			ReleaseGlyphs();
			components?.Dispose();
		}
		base.Dispose(disposing);
	}

	#region Windows Form Designer generated code

	/// <summary>
	/// Required method for Designer support - do not modify
	/// the contents of this method with the code editor.
	/// </summary>
	private void InitializeComponent() {
		_toolStrip = new System.Windows.Forms.ToolStrip();
		_printButton = new System.Windows.Forms.ToolStripButton();
		_savePdfButton = new System.Windows.Forms.ToolStripButton();
		_zoomSeparator = new System.Windows.Forms.ToolStripSeparator();
		_zoomOutButton = new System.Windows.Forms.ToolStripButton();
		_zoomLabel = new System.Windows.Forms.ToolStripLabel();
		_zoomInButton = new System.Windows.Forms.ToolStripButton();
		_actualSizeButton = new System.Windows.Forms.ToolStripButton();
		_view = new Sphere10.Framework.Windows.Forms.VisualRenderer.VisualRendererView();
		_toolStrip.SuspendLayout();
		SuspendLayout();
		//
		// _toolStrip
		//
		_toolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
		_toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _printButton, _savePdfButton, _zoomSeparator, _zoomOutButton, _zoomLabel, _zoomInButton, _actualSizeButton });
		_toolStrip.Location = new System.Drawing.Point(0, 0);
		_toolStrip.Name = "_toolStrip";
		_toolStrip.Size = new System.Drawing.Size(984, 25);
		_toolStrip.TabIndex = 1;
		_toolStrip.TabStop = true;
		//
		// _printButton
		//
		_printButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
		_printButton.Name = "_printButton";
		_printButton.Size = new System.Drawing.Size(61, 22);
		_printButton.Text = "&Print...";
		_printButton.Click += PrintButtonClick;
		//
		// _savePdfButton
		//
		_savePdfButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
		_savePdfButton.Name = "_savePdfButton";
		_savePdfButton.Size = new System.Drawing.Size(100, 22);
		_savePdfButton.Text = "&Save As PDF...";
		_savePdfButton.Click += SavePdfButtonClick;
		//
		// _zoomSeparator
		//
		_zoomSeparator.Name = "_zoomSeparator";
		_zoomSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _zoomOutButton
		//
		_zoomOutButton.AccessibleName = "Zoom Out";
		_zoomOutButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		_zoomOutButton.Name = "_zoomOutButton";
		_zoomOutButton.Size = new System.Drawing.Size(23, 22);
		_zoomOutButton.Text = "Zoom Out";
		_zoomOutButton.Click += ZoomOutButtonClick;
		//
		// _zoomLabel
		//
		_zoomLabel.AccessibleName = "Zoom";
		_zoomLabel.Name = "_zoomLabel";
		_zoomLabel.Size = new System.Drawing.Size(35, 22);
		_zoomLabel.Text = "100%";
		_zoomLabel.ToolTipText = "The magnification of the preview";
		//
		// _zoomInButton
		//
		_zoomInButton.AccessibleName = "Zoom In";
		_zoomInButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		_zoomInButton.Name = "_zoomInButton";
		_zoomInButton.Size = new System.Drawing.Size(23, 22);
		_zoomInButton.Text = "Zoom In";
		_zoomInButton.Click += ZoomInButtonClick;
		//
		// _actualSizeButton
		//
		_actualSizeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.ImageAndText;
		_actualSizeButton.Name = "_actualSizeButton";
		_actualSizeButton.Size = new System.Drawing.Size(84, 22);
		_actualSizeButton.Text = "&Actual Size";
		_actualSizeButton.Click += ActualSizeButtonClick;
		//
		// _view
		//
		_view.Dock = System.Windows.Forms.DockStyle.Fill;
		_view.Location = new System.Drawing.Point(0, 25);
		_view.Name = "_view";
		_view.Size = new System.Drawing.Size(984, 736);
		_view.TabIndex = 0;
		_view.EngineStateChanged += ViewEngineStateChanged;
		_view.ZoomFactorChanged += ViewZoomFactorChanged;
		//
		// VisualPrintPreviewForm
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		ClientSize = new System.Drawing.Size(984, 761);
		Controls.Add(_view);
		Controls.Add(_toolStrip);
		MinimizeBox = false;
		MinimumSize = new System.Drawing.Size(480, 360);
		Name = "VisualPrintPreviewForm";
		ShowIcon = false;
		ShowInTaskbar = false;
		StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
		Text = "Print Preview";
		_toolStrip.ResumeLayout(false);
		_toolStrip.PerformLayout();
		ResumeLayout(false);
		PerformLayout();
	}

	#endregion

	private System.Windows.Forms.ToolStrip _toolStrip;
	private System.Windows.Forms.ToolStripButton _printButton;
	private System.Windows.Forms.ToolStripButton _savePdfButton;
	private System.Windows.Forms.ToolStripSeparator _zoomSeparator;
	private System.Windows.Forms.ToolStripButton _zoomOutButton;
	private System.Windows.Forms.ToolStripLabel _zoomLabel;
	private System.Windows.Forms.ToolStripButton _zoomInButton;
	private System.Windows.Forms.ToolStripButton _actualSizeButton;
	private Sphere10.Framework.Windows.Forms.VisualRenderer.VisualRendererView _view;
}
