// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

partial class LogOutputDestinationWizardScreen {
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
			components?.Dispose();
			_optionFont?.Dispose();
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
		_fileRadioButton = new System.Windows.Forms.RadioButton();
		_fileDescriptionLabel = new System.Windows.Forms.Label();
		_applicationRadioButton = new System.Windows.Forms.RadioButton();
		_applicationDescriptionLabel = new System.Windows.Forms.Label();
		_standardOutputRadioButton = new System.Windows.Forms.RadioButton();
		_standardOutputDescriptionLabel = new System.Windows.Forms.Label();
		_standardErrorRadioButton = new System.Windows.Forms.RadioButton();
		_standardErrorDescriptionLabel = new System.Windows.Forms.Label();
		_screenRadioButton = new System.Windows.Forms.RadioButton();
		_screenDescriptionLabel = new System.Windows.Forms.Label();
		_availabilityLabel = new System.Windows.Forms.Label();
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
		_groupBox.Size = new System.Drawing.Size(720, 240);
		_groupBox.TabIndex = 0;
		_groupBox.TabStop = false;
		_groupBox.Text = "Choose Logging Output";
		//
		// _layoutPanel
		//
		_layoutPanel.ColumnCount = 2;
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Controls.Add(_fileRadioButton, 0, 0);
		_layoutPanel.Controls.Add(_fileDescriptionLabel, 1, 0);
		_layoutPanel.Controls.Add(_applicationRadioButton, 0, 1);
		_layoutPanel.Controls.Add(_applicationDescriptionLabel, 1, 1);
		_layoutPanel.Controls.Add(_standardOutputRadioButton, 0, 2);
		_layoutPanel.Controls.Add(_standardOutputDescriptionLabel, 1, 2);
		_layoutPanel.Controls.Add(_standardErrorRadioButton, 0, 3);
		_layoutPanel.Controls.Add(_standardErrorDescriptionLabel, 1, 3);
		_layoutPanel.Controls.Add(_screenRadioButton, 0, 4);
		_layoutPanel.Controls.Add(_screenDescriptionLabel, 1, 4);
		_layoutPanel.Controls.Add(_availabilityLabel, 0, 5);
		_layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		_layoutPanel.Location = new System.Drawing.Point(10, 22);
		_layoutPanel.Name = "_layoutPanel";
		_layoutPanel.RowCount = 7;
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		_layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layoutPanel.Size = new System.Drawing.Size(700, 210);
		_layoutPanel.TabIndex = 0;
		//
		// _fileRadioButton
		//
		_fileRadioButton.AccessibleDescription = "Save messages to a text file. Choose append or rolling files in the next steps.";
		_fileRadioButton.AutoSize = true;
		_fileRadioButton.Checked = true;
		_fileRadioButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
		_fileRadioButton.Margin = new System.Windows.Forms.Padding(0, 4, 12, 4);
		_fileRadioButton.Name = "_fileRadioButton";
		_fileRadioButton.TabIndex = 0;
		_fileRadioButton.TabStop = true;
		_fileRadioButton.Text = "File";
		_actionToolTip.SetToolTip(_fileRadioButton, "Write messages to a file with optional rolling limits.");
		_fileRadioButton.UseVisualStyleBackColor = true;
		//
		// _fileDescriptionLabel
		//
		_fileDescriptionLabel.AutoSize = true;
		_fileDescriptionLabel.Cursor = System.Windows.Forms.Cursors.Hand;
		_fileDescriptionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_fileDescriptionLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
		_fileDescriptionLabel.Name = "_fileDescriptionLabel";
		_fileDescriptionLabel.TabIndex = 1;
		_fileDescriptionLabel.Text = "Save messages to a text file. Choose append or rolling files in the next steps.";
		_fileDescriptionLabel.Click += OptionDescriptionLabel_Click;
		//
		// _applicationRadioButton
		//
		_applicationRadioButton.AccessibleDescription = "Send messages to the running application's diagnostic logger supplied by the host.";
		_applicationRadioButton.AutoSize = true;
		_applicationRadioButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
		_applicationRadioButton.Margin = new System.Windows.Forms.Padding(0, 4, 12, 4);
		_applicationRadioButton.Name = "_applicationRadioButton";
		_applicationRadioButton.TabIndex = 2;
		_applicationRadioButton.Text = "Windows Application Log";
		_actionToolTip.SetToolTip(_applicationRadioButton, "Send messages to the application logger configured by the host.");
		_applicationRadioButton.UseVisualStyleBackColor = true;
		//
		// _applicationDescriptionLabel
		//
		_applicationDescriptionLabel.AutoSize = true;
		_applicationDescriptionLabel.Cursor = System.Windows.Forms.Cursors.Hand;
		_applicationDescriptionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_applicationDescriptionLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
		_applicationDescriptionLabel.Name = "_applicationDescriptionLabel";
		_applicationDescriptionLabel.TabIndex = 3;
		_applicationDescriptionLabel.Text = "Send messages to the running application's diagnostic logger supplied by the host.";
		_applicationDescriptionLabel.Click += OptionDescriptionLabel_Click;
		//
		// _standardOutputRadioButton
		//
		_standardOutputRadioButton.AccessibleDescription = "Write messages to the process's standard output stream (Console.Out).";
		_standardOutputRadioButton.AutoSize = true;
		_standardOutputRadioButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
		_standardOutputRadioButton.Margin = new System.Windows.Forms.Padding(0, 4, 12, 4);
		_standardOutputRadioButton.Name = "_standardOutputRadioButton";
		_standardOutputRadioButton.TabIndex = 4;
		_standardOutputRadioButton.Text = "Standard Output";
		_actionToolTip.SetToolTip(_standardOutputRadioButton, "Write messages to the process standard output stream.");
		_standardOutputRadioButton.UseVisualStyleBackColor = true;
		//
		// _standardOutputDescriptionLabel
		//
		_standardOutputDescriptionLabel.AutoSize = true;
		_standardOutputDescriptionLabel.Cursor = System.Windows.Forms.Cursors.Hand;
		_standardOutputDescriptionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_standardOutputDescriptionLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
		_standardOutputDescriptionLabel.Name = "_standardOutputDescriptionLabel";
		_standardOutputDescriptionLabel.TabIndex = 5;
		_standardOutputDescriptionLabel.Text = "Write messages to the process's standard output stream (Console.Out).";
		_standardOutputDescriptionLabel.Click += OptionDescriptionLabel_Click;
		//
		// _standardErrorRadioButton
		//
		_standardErrorRadioButton.AccessibleDescription = "Write messages to the process's standard error stream (Console.Error).";
		_standardErrorRadioButton.AutoSize = true;
		_standardErrorRadioButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
		_standardErrorRadioButton.Margin = new System.Windows.Forms.Padding(0, 4, 12, 4);
		_standardErrorRadioButton.Name = "_standardErrorRadioButton";
		_standardErrorRadioButton.TabIndex = 6;
		_standardErrorRadioButton.Text = "Standard Error";
		_actionToolTip.SetToolTip(_standardErrorRadioButton, "Write messages to the process standard error stream.");
		_standardErrorRadioButton.UseVisualStyleBackColor = true;
		//
		// _standardErrorDescriptionLabel
		//
		_standardErrorDescriptionLabel.AutoSize = true;
		_standardErrorDescriptionLabel.Cursor = System.Windows.Forms.Cursors.Hand;
		_standardErrorDescriptionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_standardErrorDescriptionLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
		_standardErrorDescriptionLabel.Name = "_standardErrorDescriptionLabel";
		_standardErrorDescriptionLabel.TabIndex = 7;
		_standardErrorDescriptionLabel.Text = "Write messages to the process's standard error stream (Console.Error).";
		_standardErrorDescriptionLabel.Click += OptionDescriptionLabel_Click;
		//
		// _screenRadioButton
		//
		_screenRadioButton.AccessibleDescription = "View messages in a separate Log Output screen that stays available for review.";
		_screenRadioButton.AutoSize = true;
		_screenRadioButton.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
		_screenRadioButton.Margin = new System.Windows.Forms.Padding(0, 4, 12, 4);
		_screenRadioButton.Name = "_screenRadioButton";
		_screenRadioButton.TabIndex = 8;
		_screenRadioButton.Text = "Screen";
		_actionToolTip.SetToolTip(_screenRadioButton, "Open a bounded log output screen, undocked by default.");
		_screenRadioButton.UseVisualStyleBackColor = true;
		//
		// _screenDescriptionLabel
		//
		_screenDescriptionLabel.AutoSize = true;
		_screenDescriptionLabel.Cursor = System.Windows.Forms.Cursors.Hand;
		_screenDescriptionLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_screenDescriptionLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 4);
		_screenDescriptionLabel.Name = "_screenDescriptionLabel";
		_screenDescriptionLabel.TabIndex = 9;
		_screenDescriptionLabel.Text = "View messages in a separate Log Output screen that stays available for review.";
		_screenDescriptionLabel.Click += OptionDescriptionLabel_Click;
		//
		// _availabilityLabel
		//
		_availabilityLabel.AutoSize = true;
		_layoutPanel.SetColumnSpan(_availabilityLabel, 2);
		_availabilityLabel.Dock = System.Windows.Forms.DockStyle.Fill;
		_availabilityLabel.ForeColor = System.Drawing.SystemColors.GrayText;
		_availabilityLabel.Margin = new System.Windows.Forms.Padding(0, 8, 0, 0);
		_availabilityLabel.Name = "_availabilityLabel";
		_availabilityLabel.TabIndex = 10;
		_availabilityLabel.Text = "Windows Application Log requires a logger supplied by the host.";
		//
		// LogOutputDestinationWizardScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_groupBox);
		Name = "LogOutputDestinationWizardScreen";
		Size = new System.Drawing.Size(720, 240);
		_groupBox.ResumeLayout(false);
		_layoutPanel.ResumeLayout(false);
		_layoutPanel.PerformLayout();
		ResumeLayout(false);
	}

	#endregion

	private System.Windows.Forms.ToolTip _actionToolTip;
	private System.Windows.Forms.GroupBox _groupBox;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private System.Windows.Forms.RadioButton _fileRadioButton;
	private System.Windows.Forms.Label _fileDescriptionLabel;
	private System.Windows.Forms.RadioButton _applicationRadioButton;
	private System.Windows.Forms.Label _applicationDescriptionLabel;
	private System.Windows.Forms.RadioButton _standardOutputRadioButton;
	private System.Windows.Forms.Label _standardOutputDescriptionLabel;
	private System.Windows.Forms.RadioButton _standardErrorRadioButton;
	private System.Windows.Forms.Label _standardErrorDescriptionLabel;
	private System.Windows.Forms.RadioButton _screenRadioButton;
	private System.Windows.Forms.Label _screenDescriptionLabel;
	private System.Windows.Forms.Label _availabilityLabel;
}
