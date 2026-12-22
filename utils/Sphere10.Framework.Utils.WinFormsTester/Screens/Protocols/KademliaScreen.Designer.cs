// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Utils.WinFormsTester;

partial class KademliaScreen {
	/// <summary>
	/// Required designer variable.
	/// </summary>
	private System.ComponentModel.IContainer components = null;

	/// <summary>
	/// Clean up any resources being used.
	/// </summary>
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
		_toolBar = new System.Windows.Forms.ToolStrip();
		_startButton = new System.Windows.Forms.ToolStripButton();
		_stopButton = new System.Windows.Forms.ToolStripButton();
		_networkSeparator = new System.Windows.Forms.ToolStripSeparator();
		_addNodeButton = new System.Windows.Forms.ToolStripButton();
		_removeNodeButton = new System.Windows.Forms.ToolStripButton();
		_nodeSeparator = new System.Windows.Forms.ToolStripSeparator();
		_storeButton = new System.Windows.Forms.ToolStripButton();
		_findValueButton = new System.Windows.Forms.ToolStripButton();
		_findNodeButton = new System.Windows.Forms.ToolStripButton();
		_lookupSeparator = new System.Windows.Forms.ToolStripSeparator();
		_clearLogButton = new System.Windows.Forms.ToolStripButton();
		_layout = new System.Windows.Forms.TableLayoutPanel();
		_networkGroup = new System.Windows.Forms.GroupBox();
		_networkTable = new System.Windows.Forms.TableLayoutPanel();
		_nodeCountLabel = new System.Windows.Forms.Label();
		_nodeCount = new System.Windows.Forms.NumericUpDown();
		_bucketCapacityLabel = new System.Windows.Forms.Label();
		_bucketCapacity = new System.Windows.Forms.NumericUpDown();
		_lookupParallelismLabel = new System.Windows.Forms.Label();
		_lookupParallelism = new System.Windows.Forms.NumericUpDown();
		_settingsNote = new System.Windows.Forms.Label();
		_pairGroup = new System.Windows.Forms.GroupBox();
		_pairTable = new System.Windows.Forms.TableLayoutPanel();
		_keyLabel = new System.Windows.Forms.Label();
		_key = new System.Windows.Forms.TextBox();
		_valueLabel = new System.Windows.Forms.Label();
		_value = new System.Windows.Forms.TextBox();
		_nodesGroup = new System.Windows.Forms.GroupBox();
		_nodesList = new System.Windows.Forms.ListView();
		_endpointColumn = new System.Windows.Forms.ColumnHeader();
		_idColumn = new System.Windows.Forms.ColumnHeader();
		_contactsColumn = new System.Windows.Forms.ColumnHeader();
		_bucketsColumn = new System.Windows.Forms.ColumnHeader();
		_ownColumn = new System.Windows.Forms.ColumnHeader();
		_replicasColumn = new System.Windows.Forms.ColumnHeader();
		_cachedColumn = new System.Windows.Forms.ColumnHeader();
		_activityGroup = new System.Windows.Forms.GroupBox();
		_log = new System.Windows.Forms.TextBox();
		_statusLine = new Sphere10.Framework.Windows.Forms.ScreenStatusLine();
		_refreshTimer = new System.Windows.Forms.Timer(components);
		_toolBar.SuspendLayout();
		_layout.SuspendLayout();
		_networkGroup.SuspendLayout();
		_networkTable.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)_nodeCount).BeginInit();
		((System.ComponentModel.ISupportInitialize)_bucketCapacity).BeginInit();
		((System.ComponentModel.ISupportInitialize)_lookupParallelism).BeginInit();
		_pairGroup.SuspendLayout();
		_pairTable.SuspendLayout();
		_nodesGroup.SuspendLayout();
		_activityGroup.SuspendLayout();
		SuspendLayout();
		//
		// _toolBar
		//
		_toolBar.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
		_toolBar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { _startButton, _stopButton, _networkSeparator, _addNodeButton, _removeNodeButton, _nodeSeparator, _storeButton, _findValueButton, _findNodeButton, _lookupSeparator, _clearLogButton });
		_toolBar.Location = new System.Drawing.Point(0, 0);
		_toolBar.Name = "_toolBar";
		_toolBar.Size = new System.Drawing.Size(1000, 25);
		_toolBar.TabIndex = 0;
		//
		// _startButton
		//
		_startButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_startButton.Name = "_startButton";
		_startButton.Size = new System.Drawing.Size(80, 22);
		_startButton.Text = "Start Network";
		_startButton.Click += StartClicked;
		//
		// _stopButton
		//
		_stopButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_stopButton.Name = "_stopButton";
		_stopButton.Size = new System.Drawing.Size(80, 22);
		_stopButton.Text = "Stop Network";
		_stopButton.Click += StopClicked;
		//
		// _networkSeparator
		//
		_networkSeparator.Name = "_networkSeparator";
		_networkSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _addNodeButton
		//
		_addNodeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_addNodeButton.Name = "_addNodeButton";
		_addNodeButton.Size = new System.Drawing.Size(62, 22);
		_addNodeButton.Text = "Add Node";
		_addNodeButton.Click += AddNodeClicked;
		//
		// _removeNodeButton
		//
		_removeNodeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_removeNodeButton.Name = "_removeNodeButton";
		_removeNodeButton.Size = new System.Drawing.Size(83, 22);
		_removeNodeButton.Text = "Remove Node";
		_removeNodeButton.Click += RemoveNodeClicked;
		//
		// _nodeSeparator
		//
		_nodeSeparator.Name = "_nodeSeparator";
		_nodeSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _storeButton
		//
		_storeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_storeButton.Name = "_storeButton";
		_storeButton.Size = new System.Drawing.Size(38, 22);
		_storeButton.Text = "Store";
		_storeButton.Click += StoreClicked;
		//
		// _findValueButton
		//
		_findValueButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_findValueButton.Name = "_findValueButton";
		_findValueButton.Size = new System.Drawing.Size(65, 22);
		_findValueButton.Text = "Find Value";
		_findValueButton.Click += FindValueClicked;
		//
		// _findNodeButton
		//
		_findNodeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_findNodeButton.Name = "_findNodeButton";
		_findNodeButton.Size = new System.Drawing.Size(65, 22);
		_findNodeButton.Text = "Find Node";
		_findNodeButton.Click += FindNodeClicked;
		//
		// _lookupSeparator
		//
		_lookupSeparator.Name = "_lookupSeparator";
		_lookupSeparator.Size = new System.Drawing.Size(6, 25);
		//
		// _clearLogButton
		//
		_clearLogButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
		_clearLogButton.Name = "_clearLogButton";
		_clearLogButton.Size = new System.Drawing.Size(61, 22);
		_clearLogButton.Text = "Clear Log";
		_clearLogButton.Click += ClearLogClicked;
		//
		// _layout
		//
		_layout.ColumnCount = 2;
		_layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 240F));
		_layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layout.Controls.Add(_networkGroup, 0, 0);
		_layout.Controls.Add(_pairGroup, 0, 1);
		_layout.Controls.Add(_nodesGroup, 1, 0);
		_layout.Controls.Add(_activityGroup, 0, 2);
		_layout.Dock = System.Windows.Forms.DockStyle.Fill;
		_layout.Location = new System.Drawing.Point(0, 25);
		_layout.Name = "_layout";
		_layout.Padding = new System.Windows.Forms.Padding(3);
		_layout.RowCount = 3;
		_layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_layout.Size = new System.Drawing.Size(1000, 648);
		_layout.TabIndex = 1;
		//
		// _networkGroup
		//
		_networkGroup.AutoSize = true;
		_networkGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		_networkGroup.Controls.Add(_networkTable);
		_networkGroup.Dock = System.Windows.Forms.DockStyle.Fill;
		_networkGroup.Location = new System.Drawing.Point(6, 6);
		_networkGroup.Name = "_networkGroup";
		_networkGroup.Size = new System.Drawing.Size(234, 184);
		_networkGroup.TabIndex = 0;
		_networkGroup.TabStop = false;
		_networkGroup.Text = "Network";
		//
		// _networkTable
		//
		_networkTable.AutoSize = true;
		_networkTable.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		_networkTable.ColumnCount = 1;
		_networkTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_networkTable.Controls.Add(_nodeCountLabel, 0, 0);
		_networkTable.Controls.Add(_nodeCount, 0, 1);
		_networkTable.Controls.Add(_bucketCapacityLabel, 0, 2);
		_networkTable.Controls.Add(_bucketCapacity, 0, 3);
		_networkTable.Controls.Add(_lookupParallelismLabel, 0, 4);
		_networkTable.Controls.Add(_lookupParallelism, 0, 5);
		_networkTable.Controls.Add(_settingsNote, 0, 6);
		_networkTable.Dock = System.Windows.Forms.DockStyle.Fill;
		_networkTable.Location = new System.Drawing.Point(3, 19);
		_networkTable.Name = "_networkTable";
		_networkTable.RowCount = 7;
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_networkTable.Size = new System.Drawing.Size(228, 162);
		_networkTable.TabIndex = 0;
		//
		// _nodeCountLabel
		//
		_nodeCountLabel.AutoSize = true;
		_nodeCountLabel.Location = new System.Drawing.Point(3, 3);
		_nodeCountLabel.Margin = new System.Windows.Forms.Padding(3, 3, 3, 0);
		_nodeCountLabel.Name = "_nodeCountLabel";
		_nodeCountLabel.Size = new System.Drawing.Size(70, 15);
		_nodeCountLabel.TabIndex = 0;
		_nodeCountLabel.Text = "Node Count";
		//
		// _nodeCount
		//
		_nodeCount.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_nodeCount.Location = new System.Drawing.Point(3, 21);
		_nodeCount.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
		_nodeCount.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
		_nodeCount.Name = "_nodeCount";
		_nodeCount.Size = new System.Drawing.Size(222, 23);
		_nodeCount.TabIndex = 1;
		_nodeCount.Value = new decimal(new int[] { 8, 0, 0, 0 });
		//
		// _bucketCapacityLabel
		//
		_bucketCapacityLabel.AutoSize = true;
		_bucketCapacityLabel.Location = new System.Drawing.Point(3, 50);
		_bucketCapacityLabel.Margin = new System.Windows.Forms.Padding(3, 3, 3, 0);
		_bucketCapacityLabel.Name = "_bucketCapacityLabel";
		_bucketCapacityLabel.Size = new System.Drawing.Size(116, 15);
		_bucketCapacityLabel.TabIndex = 2;
		_bucketCapacityLabel.Text = "Bucket Capacity (k)";
		//
		// _bucketCapacity
		//
		_bucketCapacity.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_bucketCapacity.Location = new System.Drawing.Point(3, 68);
		_bucketCapacity.Maximum = new decimal(new int[] { 40, 0, 0, 0 });
		_bucketCapacity.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
		_bucketCapacity.Name = "_bucketCapacity";
		_bucketCapacity.Size = new System.Drawing.Size(222, 23);
		_bucketCapacity.TabIndex = 3;
		_bucketCapacity.Value = new decimal(new int[] { 20, 0, 0, 0 });
		//
		// _lookupParallelismLabel
		//
		_lookupParallelismLabel.AutoSize = true;
		_lookupParallelismLabel.Location = new System.Drawing.Point(3, 97);
		_lookupParallelismLabel.Margin = new System.Windows.Forms.Padding(3, 3, 3, 0);
		_lookupParallelismLabel.Name = "_lookupParallelismLabel";
		_lookupParallelismLabel.Size = new System.Drawing.Size(136, 15);
		_lookupParallelismLabel.TabIndex = 4;
		_lookupParallelismLabel.Text = "Lookup Parallelism (α)";
		//
		// _lookupParallelism
		//
		_lookupParallelism.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_lookupParallelism.Location = new System.Drawing.Point(3, 115);
		_lookupParallelism.Maximum = new decimal(new int[] { 40, 0, 0, 0 });
		_lookupParallelism.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
		_lookupParallelism.Name = "_lookupParallelism";
		_lookupParallelism.Size = new System.Drawing.Size(222, 23);
		_lookupParallelism.TabIndex = 5;
		_lookupParallelism.Value = new decimal(new int[] { 3, 0, 0, 0 });
		//
		// _settingsNote
		//
		_settingsNote.AutoSize = true;
		_settingsNote.ForeColor = System.Drawing.SystemColors.GrayText;
		_settingsNote.Location = new System.Drawing.Point(3, 144);
		_settingsNote.Margin = new System.Windows.Forms.Padding(3, 3, 3, 3);
		_settingsNote.Name = "_settingsNote";
		_settingsNote.Size = new System.Drawing.Size(150, 15);
		_settingsNote.TabIndex = 6;
		_settingsNote.Text = "Requires a stopped network";
		_settingsNote.Visible = false;
		//
		// _pairGroup
		//
		_pairGroup.AutoSize = true;
		_pairGroup.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		_pairGroup.Controls.Add(_pairTable);
		_pairGroup.Dock = System.Windows.Forms.DockStyle.Fill;
		_pairGroup.Location = new System.Drawing.Point(6, 196);
		_pairGroup.Name = "_pairGroup";
		_pairGroup.Size = new System.Drawing.Size(234, 116);
		_pairGroup.TabIndex = 1;
		_pairGroup.TabStop = false;
		_pairGroup.Text = "Pair";
		//
		// _pairTable
		//
		_pairTable.AutoSize = true;
		_pairTable.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		_pairTable.ColumnCount = 1;
		_pairTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		_pairTable.Controls.Add(_keyLabel, 0, 0);
		_pairTable.Controls.Add(_key, 0, 1);
		_pairTable.Controls.Add(_valueLabel, 0, 2);
		_pairTable.Controls.Add(_value, 0, 3);
		_pairTable.Dock = System.Windows.Forms.DockStyle.Fill;
		_pairTable.Location = new System.Drawing.Point(3, 19);
		_pairTable.Name = "_pairTable";
		_pairTable.RowCount = 4;
		_pairTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_pairTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_pairTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_pairTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
		_pairTable.Size = new System.Drawing.Size(228, 94);
		_pairTable.TabIndex = 0;
		//
		// _keyLabel
		//
		_keyLabel.AutoSize = true;
		_keyLabel.Location = new System.Drawing.Point(3, 3);
		_keyLabel.Margin = new System.Windows.Forms.Padding(3, 3, 3, 0);
		_keyLabel.Name = "_keyLabel";
		_keyLabel.Size = new System.Drawing.Size(26, 15);
		_keyLabel.TabIndex = 0;
		_keyLabel.Text = "Key";
		//
		// _key
		//
		_key.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_key.Location = new System.Drawing.Point(3, 21);
		_key.Name = "_key";
		_key.Size = new System.Drawing.Size(222, 23);
		_key.TabIndex = 1;
		_key.TextChanged += InputChanged;
		//
		// _valueLabel
		//
		_valueLabel.AutoSize = true;
		_valueLabel.Location = new System.Drawing.Point(3, 50);
		_valueLabel.Margin = new System.Windows.Forms.Padding(3, 3, 3, 0);
		_valueLabel.Name = "_valueLabel";
		_valueLabel.Size = new System.Drawing.Size(35, 15);
		_valueLabel.TabIndex = 2;
		_valueLabel.Text = "Value";
		//
		// _value
		//
		_value.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
		_value.Location = new System.Drawing.Point(3, 68);
		_value.Name = "_value";
		_value.Size = new System.Drawing.Size(222, 23);
		_value.TabIndex = 3;
		//
		// _nodesGroup
		//
		_nodesGroup.Controls.Add(_nodesList);
		_nodesGroup.Dock = System.Windows.Forms.DockStyle.Fill;
		_nodesGroup.Location = new System.Drawing.Point(246, 6);
		_nodesGroup.Name = "_nodesGroup";
		_layout.SetRowSpan(_nodesGroup, 2);
		_nodesGroup.Size = new System.Drawing.Size(748, 306);
		_nodesGroup.TabIndex = 2;
		_nodesGroup.TabStop = false;
		_nodesGroup.Text = "Nodes";
		//
		// _nodesList
		//
		_nodesList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] { _endpointColumn, _idColumn, _contactsColumn, _bucketsColumn, _ownColumn, _replicasColumn, _cachedColumn });
		_nodesList.Dock = System.Windows.Forms.DockStyle.Fill;
		_nodesList.FullRowSelect = true;
		_nodesList.HideSelection = false;
		_nodesList.Location = new System.Drawing.Point(3, 19);
		_nodesList.MultiSelect = false;
		_nodesList.Name = "_nodesList";
		_nodesList.Size = new System.Drawing.Size(742, 284);
		_nodesList.TabIndex = 0;
		_nodesList.UseCompatibleStateImageBehavior = false;
		_nodesList.View = System.Windows.Forms.View.Details;
		_nodesList.SelectedIndexChanged += InputChanged;
		//
		// _endpointColumn
		//
		_endpointColumn.Text = "Endpoint";
		_endpointColumn.Width = 120;
		//
		// _idColumn
		//
		_idColumn.Text = "Node ID";
		_idColumn.Width = 320;
		//
		// _contactsColumn
		//
		_contactsColumn.Text = "Contacts";
		_contactsColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		_contactsColumn.Width = 65;
		//
		// _bucketsColumn
		//
		_bucketsColumn.Text = "Buckets";
		_bucketsColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		_bucketsColumn.Width = 60;
		//
		// _ownColumn
		//
		_ownColumn.Text = "Own";
		_ownColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		_ownColumn.Width = 50;
		//
		// _replicasColumn
		//
		_replicasColumn.Text = "Replicas";
		_replicasColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		_replicasColumn.Width = 60;
		//
		// _cachedColumn
		//
		_cachedColumn.Text = "Cached";
		_cachedColumn.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		_cachedColumn.Width = 60;
		//
		// _activityGroup
		//
		_layout.SetColumnSpan(_activityGroup, 2);
		_activityGroup.Controls.Add(_log);
		_activityGroup.Dock = System.Windows.Forms.DockStyle.Fill;
		_activityGroup.Location = new System.Drawing.Point(6, 318);
		_activityGroup.Name = "_activityGroup";
		_activityGroup.Size = new System.Drawing.Size(988, 324);
		_activityGroup.TabIndex = 3;
		_activityGroup.TabStop = false;
		_activityGroup.Text = "Activity";
		//
		// _log
		//
		_log.BackColor = System.Drawing.SystemColors.Window;
		_log.Dock = System.Windows.Forms.DockStyle.Fill;
		_log.Font = new System.Drawing.Font("Consolas", 9F);
		_log.Location = new System.Drawing.Point(3, 19);
		_log.Multiline = true;
		_log.Name = "_log";
		_log.ReadOnly = true;
		_log.ScrollBars = System.Windows.Forms.ScrollBars.Both;
		_log.Size = new System.Drawing.Size(982, 302);
		_log.TabIndex = 0;
		_log.WordWrap = false;
		//
		// _statusLine
		//
		_statusLine.Location = new System.Drawing.Point(0, 673);
		_statusLine.Name = "_statusLine";
		_statusLine.Size = new System.Drawing.Size(1000, 27);
		_statusLine.TabIndex = 2;
		_statusLine.Text = "No network running";
		//
		// _refreshTimer
		//
		_refreshTimer.Interval = 1000;
		_refreshTimer.Tick += RefreshTimerTicked;
		//
		// KademliaScreen
		//
		AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
		AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		Controls.Add(_layout);
		Controls.Add(_statusLine);
		Controls.Add(_toolBar);
		Name = "KademliaScreen";
		ScreenToolBar = _toolBar;
		Size = new System.Drawing.Size(1000, 700);
		StatusLine = _statusLine;
		_toolBar.ResumeLayout(false);
		_toolBar.PerformLayout();
		_layout.ResumeLayout(false);
		_layout.PerformLayout();
		_networkGroup.ResumeLayout(false);
		_networkGroup.PerformLayout();
		_networkTable.ResumeLayout(false);
		_networkTable.PerformLayout();
		((System.ComponentModel.ISupportInitialize)_nodeCount).EndInit();
		((System.ComponentModel.ISupportInitialize)_bucketCapacity).EndInit();
		((System.ComponentModel.ISupportInitialize)_lookupParallelism).EndInit();
		_pairGroup.ResumeLayout(false);
		_pairGroup.PerformLayout();
		_pairTable.ResumeLayout(false);
		_pairTable.PerformLayout();
		_nodesGroup.ResumeLayout(false);
		_activityGroup.ResumeLayout(false);
		_activityGroup.PerformLayout();
		ResumeLayout(false);
		PerformLayout();
	}

	#endregion

	private System.Windows.Forms.ToolStrip _toolBar;
	private System.Windows.Forms.ToolStripButton _startButton;
	private System.Windows.Forms.ToolStripButton _stopButton;
	private System.Windows.Forms.ToolStripSeparator _networkSeparator;
	private System.Windows.Forms.ToolStripButton _addNodeButton;
	private System.Windows.Forms.ToolStripButton _removeNodeButton;
	private System.Windows.Forms.ToolStripSeparator _nodeSeparator;
	private System.Windows.Forms.ToolStripButton _storeButton;
	private System.Windows.Forms.ToolStripButton _findValueButton;
	private System.Windows.Forms.ToolStripButton _findNodeButton;
	private System.Windows.Forms.ToolStripSeparator _lookupSeparator;
	private System.Windows.Forms.ToolStripButton _clearLogButton;
	private System.Windows.Forms.TableLayoutPanel _layout;
	private System.Windows.Forms.GroupBox _networkGroup;
	private System.Windows.Forms.TableLayoutPanel _networkTable;
	private System.Windows.Forms.Label _nodeCountLabel;
	private System.Windows.Forms.NumericUpDown _nodeCount;
	private System.Windows.Forms.Label _bucketCapacityLabel;
	private System.Windows.Forms.NumericUpDown _bucketCapacity;
	private System.Windows.Forms.Label _lookupParallelismLabel;
	private System.Windows.Forms.NumericUpDown _lookupParallelism;
	private System.Windows.Forms.Label _settingsNote;
	private System.Windows.Forms.GroupBox _pairGroup;
	private System.Windows.Forms.TableLayoutPanel _pairTable;
	private System.Windows.Forms.Label _keyLabel;
	private System.Windows.Forms.TextBox _key;
	private System.Windows.Forms.Label _valueLabel;
	private System.Windows.Forms.TextBox _value;
	private System.Windows.Forms.GroupBox _nodesGroup;
	private System.Windows.Forms.ListView _nodesList;
	private System.Windows.Forms.ColumnHeader _endpointColumn;
	private System.Windows.Forms.ColumnHeader _idColumn;
	private System.Windows.Forms.ColumnHeader _contactsColumn;
	private System.Windows.Forms.ColumnHeader _bucketsColumn;
	private System.Windows.Forms.ColumnHeader _ownColumn;
	private System.Windows.Forms.ColumnHeader _replicasColumn;
	private System.Windows.Forms.ColumnHeader _cachedColumn;
	private System.Windows.Forms.GroupBox _activityGroup;
	private System.Windows.Forms.TextBox _log;
	private Sphere10.Framework.Windows.Forms.ScreenStatusLine _statusLine;
	private System.Windows.Forms.Timer _refreshTimer;
}
