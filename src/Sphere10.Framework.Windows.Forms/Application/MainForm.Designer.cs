// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms {
	partial class MainForm {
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
				UnmergeApplicationCommands();
				ScreenHost?.Dispose();
			}
			if (disposing && (components != null)) {
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent() {
			_menuStrip = new System.Windows.Forms.MenuStrip();
			_helpToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_optionsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_screenOptionsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_applicationHelpSeparator = new System.Windows.Forms.ToolStripSeparator();
			_contextHelpToolStripButton = new System.Windows.Forms.ToolStripButton();
			_screensMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_noOpenScreensMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_screensSeparator = new System.Windows.Forms.ToolStripSeparator();
			_closeAllScreensMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_closeOtherScreensMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			fileToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			exitToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_userguideToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_contextHelpToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
			_requestAFeatureToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			sendACommentToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			reportABugToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			toolStripSeparator4 = new System.Windows.Forms.ToolStripSeparator();
			_aboutToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
			_statusStrip = new System.Windows.Forms.StatusStrip();
			_statusLabel = new System.Windows.Forms.ToolStripStatusLabel();
			_loadingCircle = new Sphere10.Framework.Windows.Forms.LoadingCircleToolStripMenuItem();
			_loadingLabel = new System.Windows.Forms.ToolStripStatusLabel();
			_toolStrip = new System.Windows.Forms.ToolStrip();
			_menuStrip.SuspendLayout();
			_statusStrip.SuspendLayout();
			SuspendLayout();
			// 
			// _menuStrip
			// 
			_menuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { fileToolStripMenuItem, _screensMenuItem, _optionsMenuItem, _helpToolStripMenuItem });
			_menuStrip.Location = new System.Drawing.Point(0, 0);
			_menuStrip.Name = "_menuStrip";
			_menuStrip.ShowItemToolTips = true;
			_menuStrip.Size = new System.Drawing.Size(664, 24);
			_menuStrip.TabIndex = 3;
			_menuStrip.Text = "menuStrip1";
			//
			// Help and Options remain editable on the actual base menu surface.
			//
			_helpToolStripMenuItem.Name = "_helpToolStripMenuItem";
			_helpToolStripMenuItem.Text = "Help";
			_helpToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
				_userguideToolStripMenuItem, _contextHelpToolStripMenuItem, toolStripSeparator1,
				_requestAFeatureToolStripMenuItem, sendACommentToolStripMenuItem, reportABugToolStripMenuItem,
				toolStripSeparator4, _aboutToolStripMenuItem
			});
			_optionsMenuItem.Name = "_optionsMenuItem";
			_optionsMenuItem.Text = "&Options";
			_optionsMenuItem.DropDownItems.Add(_screenOptionsMenuItem);
			_screenOptionsMenuItem.Name = "_screenOptionsMenuItem";
			_screenOptionsMenuItem.Text = "Screen &Options...";
			_screenOptionsMenuItem.ToolTipText = "Edit the registered application, plugin, block and screen settings.";
			_screenOptionsMenuItem.Click += ScreenOptionsClick;
			//
			// Screens
			//
			_screensMenuItem.Name = "_screensMenuItem";
			_screensMenuItem.Text = "Screens";
			_screensMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { _noOpenScreensMenuItem, _screensSeparator, _closeAllScreensMenuItem, _closeOtherScreensMenuItem });
			_screensMenuItem.DropDownOpening += ScreensMenuOpening;
			_noOpenScreensMenuItem.Name = "_noOpenScreensMenuItem";
			_noOpenScreensMenuItem.Text = "No Open Screens";
			_noOpenScreensMenuItem.Enabled = false;
			_screensSeparator.Name = "_screensSeparator";
			_closeAllScreensMenuItem.Name = "_closeAllScreensMenuItem";
			_closeAllScreensMenuItem.Text = "Close All";
			_closeAllScreensMenuItem.ToolTipText = "Close every screen that permits closing.";
			_closeAllScreensMenuItem.Enabled = false;
			_closeAllScreensMenuItem.Click += CloseAllScreensClicked;
			_closeOtherScreensMenuItem.Name = "_closeOtherScreensMenuItem";
			_closeOtherScreensMenuItem.Text = "Close All Others";
			_closeOtherScreensMenuItem.ToolTipText = "Close other screens that permit closing, keeping the active screen.";
			_closeOtherScreensMenuItem.Enabled = false;
			_closeOtherScreensMenuItem.Click += CloseOtherScreensClicked;
			// 
			// fileToolStripMenuItem
			// 
			fileToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] { exitToolStripMenuItem });
			fileToolStripMenuItem.Name = "fileToolStripMenuItem";
			fileToolStripMenuItem.Size = new System.Drawing.Size(37, 20);
			fileToolStripMenuItem.Text = "File";
			// 
			// exitToolStripMenuItem
			// 
			exitToolStripMenuItem.Name = "exitToolStripMenuItem";
			exitToolStripMenuItem.Size = new System.Drawing.Size(93, 22);
			exitToolStripMenuItem.Text = "E&xit";
			exitToolStripMenuItem.ToolTipText = "Exit the application using its normal shutdown checks.";
			exitToolStripMenuItem.Click += Exit_Click;
			// 
			// _userguideToolStripMenuItem
			// 
			_userguideToolStripMenuItem.Name = "_userguideToolStripMenuItem";
			_userguideToolStripMenuItem.Size = new System.Drawing.Size(186, 22);
			_userguideToolStripMenuItem.Text = "User Guide";
			_userguideToolStripMenuItem.ToolTipText = "Open the application's user guide.";
			_userguideToolStripMenuItem.Click += UserGuide_Click;
			// 
			// _contextHelpToolStripMenuItem
			// 
			_contextHelpToolStripMenuItem.Image = Resources.Help_16x16x32;
			_contextHelpToolStripMenuItem.Name = "_contextHelpToolStripMenuItem";
			_contextHelpToolStripMenuItem.Size = new System.Drawing.Size(186, 22);
			_contextHelpToolStripMenuItem.Text = "Context Help";
			_contextHelpToolStripMenuItem.ToolTipText = "Open help for the active screen.";
			_contextHelpToolStripMenuItem.Click += ContextHelp_Click;
			// 
			// toolStripSeparator1
			// 
			toolStripSeparator1.Name = "toolStripSeparator1";
			toolStripSeparator1.Size = new System.Drawing.Size(183, 6);
			// 
			// _requestAFeatureToolStripMenuItem
			// 
			_requestAFeatureToolStripMenuItem.Name = "_requestAFeatureToolStripMenuItem";
			_requestAFeatureToolStripMenuItem.Size = new System.Drawing.Size(186, 22);
			_requestAFeatureToolStripMenuItem.Text = "Request A Feature";
			_requestAFeatureToolStripMenuItem.ToolTipText = "Open the application's feature request form.";
			_requestAFeatureToolStripMenuItem.Click += RequestAFeature_Click;
			// 
			// sendACommentToolStripMenuItem
			// 
			sendACommentToolStripMenuItem.Name = "sendACommentToolStripMenuItem";
			sendACommentToolStripMenuItem.Size = new System.Drawing.Size(186, 22);
			sendACommentToolStripMenuItem.Text = "Send A Comment";
			sendACommentToolStripMenuItem.ToolTipText = "Open the application's feedback form.";
			sendACommentToolStripMenuItem.Click += SendComment_Click;
			// 
			// reportABugToolStripMenuItem
			// 
			reportABugToolStripMenuItem.Name = "reportABugToolStripMenuItem";
			reportABugToolStripMenuItem.Size = new System.Drawing.Size(186, 22);
			reportABugToolStripMenuItem.Text = "Report A Bug";
			reportABugToolStripMenuItem.ToolTipText = "Open the application's bug report form.";
			reportABugToolStripMenuItem.Click += ReportABug_Click;
			// 
			// toolStripSeparator4
			// 
			toolStripSeparator4.Name = "toolStripSeparator4";
			toolStripSeparator4.Size = new System.Drawing.Size(183, 6);
			// 
			// _aboutToolStripMenuItem
			// 
			_aboutToolStripMenuItem.Name = "_aboutToolStripMenuItem";
			_aboutToolStripMenuItem.Size = new System.Drawing.Size(186, 22);
			_aboutToolStripMenuItem.Text = "About";
			_aboutToolStripMenuItem.ToolTipText = "Show product, version and license information.";
			_aboutToolStripMenuItem.Click += About_Click;
			// 
			// _statusStrip
			// 
			_statusStrip.AutoSize = false;
			_statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _statusLabel, _loadingCircle, _loadingLabel });
			_statusStrip.Location = new System.Drawing.Point(0, 393);
			_statusStrip.Name = "_statusStrip";
			_statusStrip.Size = new System.Drawing.Size(664, 22);
			_statusStrip.TabIndex = 4;
			_statusStrip.Text = "statusStrip";
			//
			// _statusLabel
			//
			_statusLabel.Name = "_statusLabel";
			_statusLabel.Size = new System.Drawing.Size(81, 17);
			_statusLabel.Spring = true;
			_statusLabel.Text = "Design Time...";
			_statusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
			//
			// _loadingCircle
			//
			_loadingCircle.AccessibleName = "Working";
			_loadingCircle.AutoSize = false;
			_loadingCircle.LoadingCircleControl.StylePreset = Sphere10.Framework.Windows.Forms.LoadingCircle.StylePresets.MacOSX;
			_loadingCircle.Name = "_loadingCircle";
			_loadingCircle.Size = new System.Drawing.Size(16, 17);
			_loadingCircle.Visible = false;
			//
			// _loadingLabel
			//
			_loadingLabel.Name = "_loadingLabel";
			_loadingLabel.Size = new System.Drawing.Size(0, 17);
			_loadingLabel.Visible = false;
			// 
			// _toolStrip
			// 
			_toolStrip.Location = new System.Drawing.Point(0, 24);
			_toolStrip.Name = "_toolStrip";
			_toolStrip.Size = new System.Drawing.Size(664, 25);
			_toolStrip.TabIndex = 5;
			_toolStrip.Text = "toolStrip1";
			_toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _applicationHelpSeparator, _contextHelpToolStripButton });
			_applicationHelpSeparator.Name = "_applicationHelpSeparator";
			_contextHelpToolStripButton.Name = "_contextHelpToolStripButton";
			_contextHelpToolStripButton.Image = Resources.Help_16x16x32;
			_contextHelpToolStripButton.ToolTipText = "Get help for currently opened screen";
			_contextHelpToolStripButton.Click += ContextHelp_Click;
			// 
			// MainForm
			// 
			AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
			ClientSize = new System.Drawing.Size(664, 415);
			Controls.Add(_toolStrip);
			Controls.Add(_statusStrip);
			Controls.Add(_menuStrip);
			Name = "MainForm";
			_menuStrip.ResumeLayout(false);
			_menuStrip.PerformLayout();
			_statusStrip.ResumeLayout(false);
			_statusStrip.PerformLayout();
			ResumeLayout(false);
			PerformLayout();
		}

		#endregion

		private System.Windows.Forms.ToolStripMenuItem fileToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _helpToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _optionsMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _screenOptionsMenuItem;
		private System.Windows.Forms.ToolStripSeparator _applicationHelpSeparator;
		private System.Windows.Forms.ToolStripButton _contextHelpToolStripButton;
		private System.Windows.Forms.ToolStripMenuItem _screensMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _noOpenScreensMenuItem;
		private System.Windows.Forms.ToolStripSeparator _screensSeparator;
		private System.Windows.Forms.ToolStripMenuItem _closeAllScreensMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _closeOtherScreensMenuItem;
		private System.Windows.Forms.ToolStripMenuItem exitToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _userguideToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem _contextHelpToolStripMenuItem;
		private System.Windows.Forms.ToolStripSeparator toolStripSeparator1;
		private System.Windows.Forms.ToolStripMenuItem _requestAFeatureToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem sendACommentToolStripMenuItem;
		private System.Windows.Forms.ToolStripMenuItem reportABugToolStripMenuItem;
		private System.Windows.Forms.ToolStripSeparator toolStripSeparator4;
		private System.Windows.Forms.ToolStripMenuItem _aboutToolStripMenuItem;
		private System.Windows.Forms.ToolStripStatusLabel _statusLabel;
		private Sphere10.Framework.Windows.Forms.LoadingCircleToolStripMenuItem _loadingCircle;
		private System.Windows.Forms.ToolStripStatusLabel _loadingLabel;
		protected System.Windows.Forms.MenuStrip _menuStrip;
		protected System.Windows.Forms.StatusStrip _statusStrip;
		protected System.Windows.Forms.ToolStrip _toolStrip;
		
	}
}

