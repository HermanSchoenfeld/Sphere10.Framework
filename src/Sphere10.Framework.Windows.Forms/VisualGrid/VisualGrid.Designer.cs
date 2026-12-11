// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Forms;

// Owns designer-created controls, their native layout and control disposal.
// Behavior is organized in the other VisualGrid partials; source ownership remains with the caller.
partial class VisualGrid {
	/// <summary>
	/// Required designer variable.
	/// </summary>
	private System.ComponentModel.IContainer _components = null;
	private System.Windows.Forms.TableLayoutPanel _layoutPanel;
	private Sphere10.Framework.Windows.Forms.LoadingCircle _initialLoadingCircle;
	private System.Windows.Forms.TableLayoutPanel _topPanel;
	private System.Windows.Forms.Button _createButton;
	private System.Windows.Forms.Button _deleteButton;
	private System.Windows.Forms.TableLayoutPanel _bottomPanel;
	private System.Windows.Forms.FlowLayoutPanel _pagingControlsPanel;
	private System.Windows.Forms.FlowLayoutPanel _totalRecordsPanel;
	private System.Windows.Forms.ToolStrip _pageModeToolStrip;
	private Sphere10.Framework.Windows.Forms.ToolStripChoiceSelector _pageModeButton;
	private System.Windows.Forms.FlowLayoutPanel _manualPageSizePanel;
	private System.Windows.Forms.FlowLayoutPanel _pageNavigationPanel;
	private System.Windows.Forms.Label _label3;
	private System.Windows.Forms.Label _pageSizeLabel;
	private System.Windows.Forms.Label _label4;
	private System.Windows.Forms.Label _totalRecordsLabel;
	private System.Windows.Forms.NumericUpDown _pageSizeUpDown;
	private SearchTextBox _searchTextBox;
	private System.Windows.Forms.Label _titleLabel;
	private System.Windows.Forms.Button _nextPageButton;
	private System.Windows.Forms.Button _previousPageButton;
	private System.Windows.Forms.Button _lastPageButton;
	private System.Windows.Forms.Button _firstPageButton;
	private IntBox _pageNumberBox;
	private System.Windows.Forms.ToolStripMenuItem _deselectToolStripMenuItem;
	private System.Windows.Forms.ToolStripMenuItem _editToolStripMenuItem;
	private System.Windows.Forms.ToolStripMenuItem _deleteToolStripMenuItem;
	private System.Windows.Forms.ToolStripSeparator _selectionColumnsSeparator;
	private System.Windows.Forms.ToolStripMenuItem _selectionColumnsMenuItem;
	private System.Windows.Forms.ContextMenuStrip _selectionContextMenuStrip;
	private System.Windows.Forms.ContextMenuStrip _rowCommandMenu;
	private System.Windows.Forms.ContextMenuStrip _columnsMenu;
	private System.Windows.Forms.ToolStripMenuItem _columnsMenuItem;
	private System.Windows.Forms.Panel _gridContainerPanel;
	private SourceGrid.Grid _grid;
	private System.Windows.Forms.Label _pageCountLabel;
	private System.Windows.Forms.ToolTip _toolTips;

	/// <summary>
	/// Clean up any resources being used.
	/// </summary>
	/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
	protected override void Dispose(bool disposing) {
		if (disposing) {
			_sourceAssignmentVersion++;
			ReleaseDataSourceController();
		}
		if (disposing)
			ReleaseDataSourceNotifications();
		if (disposing)
			ReleaseColumnLayoutSource();
		if (disposing)
			_rowDetails?.Dispose();
		if (disposing)
			_rowCellViews?.Dispose();
		if (disposing)
			_outlineViews.Dispose();
		if (disposing)
			this._initialLoadingCircle.Active = false;
		if (disposing && (_components != null))
			_components.Dispose();

		base.Dispose(disposing);
	}

	// Component Designer generated code
	/// <summary>
	/// Required method for Designer support - do not modify
	/// the contents of this method with the code editor.
	/// </summary>
	private void InitializeComponent() {
		_components = new System.ComponentModel.Container();
		_toolTips = new System.Windows.Forms.ToolTip(_components);
		_rowCommandMenu = new System.Windows.Forms.ContextMenuStrip(_components);
		_rowCommandMenu.Name = "rowMenu";
		_rowCommandMenu.Opening += RowCommandMenuOpening;
		_columnsMenu = new System.Windows.Forms.ContextMenuStrip(_components);
		_columnsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		_columnsMenuItem.Name = "_columnsMenuItem";
		_columnsMenuItem.Text = "Columns...";
		_columnsMenuItem.ToolTipText = "Choose this table's columns: their order, visibility, width and stretch.";
		_columnsMenuItem.Click += new System.EventHandler(this.ColumnsMenuItemClicked);
		_columnsMenu.Items.Add(_columnsMenuItem);
		_columnsMenu.Name = "_columnsMenu";
		this._initialLoadingCircle = new Sphere10.Framework.Windows.Forms.LoadingCircle();
		this._layoutPanel = new System.Windows.Forms.TableLayoutPanel();
		this._topPanel = new System.Windows.Forms.TableLayoutPanel();
		this._titleLabel = new System.Windows.Forms.Label();
		this._createButton = new System.Windows.Forms.Button();
		this._deleteButton = new System.Windows.Forms.Button();
		this._bottomPanel = new System.Windows.Forms.TableLayoutPanel();
		this._pagingControlsPanel = new System.Windows.Forms.FlowLayoutPanel();
		this._totalRecordsPanel = new System.Windows.Forms.FlowLayoutPanel();
		this._pageModeToolStrip = new System.Windows.Forms.ToolStrip();
		this._pageModeButton = new Sphere10.Framework.Windows.Forms.ToolStripChoiceSelector();
		this._manualPageSizePanel = new System.Windows.Forms.FlowLayoutPanel();
		this._pageNavigationPanel = new System.Windows.Forms.FlowLayoutPanel();
		this._lastPageButton = new System.Windows.Forms.Button();
		this._firstPageButton = new System.Windows.Forms.Button();
		this._nextPageButton = new System.Windows.Forms.Button();
		this._pageSizeUpDown = new System.Windows.Forms.NumericUpDown();
		this._previousPageButton = new System.Windows.Forms.Button();
		this._totalRecordsLabel = new System.Windows.Forms.Label();
		_label3 = new System.Windows.Forms.Label();
		this._pageSizeLabel = new System.Windows.Forms.Label();
		this._gridContainerPanel = new System.Windows.Forms.Panel();
		_label4 = new System.Windows.Forms.Label();
		this._deselectToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this._editToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this._deleteToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this._selectionColumnsSeparator = new System.Windows.Forms.ToolStripSeparator();
		this._selectionColumnsMenuItem = new System.Windows.Forms.ToolStripMenuItem();
		this._selectionContextMenuStrip = new System.Windows.Forms.ContextMenuStrip(_components);
		this._pageCountLabel = new System.Windows.Forms.Label();
		this._searchTextBox = new Sphere10.Framework.Windows.Forms.SearchTextBox();
		this._pageNumberBox = new Sphere10.Framework.Windows.Forms.IntBox();
		this._grid = new InputGrid();
		_toolTips.SetToolTip(_searchTextBox, "Search matching records across every page.");
		_toolTips.SetToolTip(_pageSizeUpDown, "Number of matching records per page in Manual mode.");
		_toolTips.SetToolTip(_pageNumberBox, "Enter a page number to navigate the matching records.");
		_toolTips.SetToolTip(_firstPageButton, "Go to the first page of matching records.");
		_toolTips.SetToolTip(_previousPageButton, "Go to the previous page of matching records.");
		_toolTips.SetToolTip(_nextPageButton, "Go to the next page of matching records.");
		_toolTips.SetToolTip(_lastPageButton, "Go to the last page of matching records.");
		_toolTips.SetToolTip(_createButton, "Create a new record.");
		_toolTips.SetToolTip(_deleteButton, "Delete the selected record.");
		_deselectToolStripMenuItem.ToolTipText = "Clear the selected row or child-row selection.";
		_editToolStripMenuItem.ToolTipText = "Open the selected record for editing.";
		_deleteToolStripMenuItem.ToolTipText = "Delete the selected record after confirmation.";
		this._layoutPanel.SuspendLayout();
		this._topPanel.SuspendLayout();
		this._bottomPanel.SuspendLayout();
		this._pagingControlsPanel.SuspendLayout();
		this._totalRecordsPanel.SuspendLayout();
		this._pageModeToolStrip.SuspendLayout();
		this._manualPageSizePanel.SuspendLayout();
		this._pageNavigationPanel.SuspendLayout();
		((System.ComponentModel.ISupportInitialize)(this._pageSizeUpDown)).BeginInit();
		this._gridContainerPanel.SuspendLayout();
		this._selectionContextMenuStrip.SuspendLayout();
		this.SuspendLayout();
		//
		// _initialLoadingCircle
		//
		this._initialLoadingCircle.Active = false;
		this._initialLoadingCircle.BackColor = System.Drawing.SystemColors.Control;
		this._initialLoadingCircle.Dock = System.Windows.Forms.DockStyle.Fill;
		this._initialLoadingCircle.AccessibleName = "Loading Grid";
		this._initialLoadingCircle.Name = "_initialLoadingCircle";
		this._initialLoadingCircle.StylePreset = Sphere10.Framework.Windows.Forms.LoadingCircle.StylePresets.MacOSX;
		this._initialLoadingCircle.TabStop = false;
		this._initialLoadingCircle.Visible = false;
		this._initialLoadingCircle.Resize += new System.EventHandler(this.LoadingIndicatorResized);
		//
		// _layoutPanel
		//
		this._layoutPanel.ColumnCount = 1;
		this._layoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		this._layoutPanel.Controls.Add(this._topPanel, 0, 0);
		this._layoutPanel.Controls.Add(this._bottomPanel, 0, 2);
		this._layoutPanel.Controls.Add(this._gridContainerPanel, 0, 1);
		this._layoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		this._layoutPanel.Location = new System.Drawing.Point(0, 0);
		this._layoutPanel.Name = "_layoutPanel";
		this._layoutPanel.RowCount = 3;
		this._layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		this._layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
		this._layoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		this._layoutPanel.Size = new System.Drawing.Size(524, 306);
		this._layoutPanel.TabIndex = 1;
		//
		// _topPanel
		//
		this._topPanel.AutoSize = true;
		this._topPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._topPanel.ColumnCount = 4;
		this._topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
		this._topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
		this._topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		this._topPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
		this._topPanel.Controls.Add(this._createButton, 0, 0);
		this._topPanel.Controls.Add(this._deleteButton, 1, 0);
		this._topPanel.Controls.Add(this._titleLabel, 2, 0);
		this._topPanel.Controls.Add(this._searchTextBox, 3, 0);
		this._topPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		this._topPanel.Location = new System.Drawing.Point(3, 3);
		this._topPanel.Name = "_topPanel";
		this._topPanel.Padding = new System.Windows.Forms.Padding(0, 0, 0, 3);
		this._topPanel.RowCount = 1;
		this._topPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		this._topPanel.Size = new System.Drawing.Size(518, 25);
		this._topPanel.TabIndex = 2;
		//
		// _titleLabel
		//
		this._titleLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
		this._titleLabel.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
		this._titleLabel.Location = new System.Drawing.Point(62, 5);
		this._titleLabel.Margin = new System.Windows.Forms.Padding(0, 5, 6, 0);
		this._titleLabel.Name = "_titleLabel";
		this._titleLabel.Size = new System.Drawing.Size(331, 18);
		this._titleLabel.TabIndex = 3;
		this._titleLabel.Text = "label5";
		this._titleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
		this._titleLabel.UseMnemonic = false;
		//
		// _createButton
		//
		this._createButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.Plus;
		this._createButton.Location = new System.Drawing.Point(1, 2);
		this._createButton.Margin = new System.Windows.Forms.Padding(1, 2, 2, 0);
		this._createButton.Name = "_createButton";
		this._createButton.Size = new System.Drawing.Size(28, 23);
		this._createButton.TabIndex = 1;
		this._createButton.UseVisualStyleBackColor = true;
		this._createButton.Click += new System.EventHandler(this.CreateButton_Click);
		//
		// _deleteButton
		//
		this._deleteButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.Minus;
		this._deleteButton.Location = new System.Drawing.Point(32, 2);
		this._deleteButton.Margin = new System.Windows.Forms.Padding(1, 2, 2, 0);
		this._deleteButton.Name = "_deleteButton";
		this._deleteButton.Size = new System.Drawing.Size(28, 23);
		this._deleteButton.TabIndex = 0;
		this._deleteButton.Tag = "2";
		this._deleteButton.UseVisualStyleBackColor = true;
		this._deleteButton.Click += new System.EventHandler(this.DeleteButton_Click);
		//
		// _bottomPanel
		//
		this._bottomPanel.AutoSize = true;
		this._bottomPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._bottomPanel.ColumnCount = 2;
		this._bottomPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.AutoSize));
		this._bottomPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
		this._bottomPanel.Controls.Add(this._totalRecordsPanel, 0, 0);
		this._bottomPanel.Controls.Add(this._pagingControlsPanel, 1, 0);
		this._bottomPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		this._bottomPanel.Location = new System.Drawing.Point(3, 278);
		this._bottomPanel.Margin = new System.Windows.Forms.Padding(0);
		this._bottomPanel.Name = "_bottomPanel";
		this._bottomPanel.RowCount = 1;
		this._bottomPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.AutoSize));
		this._bottomPanel.Size = new System.Drawing.Size(518, 25);
		this._bottomPanel.TabIndex = 3;
		this._bottomPanel.Layout += new System.Windows.Forms.LayoutEventHandler(this.PageBarLayout);
		//
		// _pagingControlsPanel
		//
		this._pagingControlsPanel.AutoSize = true;
		this._pagingControlsPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._pagingControlsPanel.Controls.Add(this._pageNavigationPanel);
		this._pagingControlsPanel.Controls.Add(this._manualPageSizePanel);
		this._pagingControlsPanel.Controls.Add(this._pageModeToolStrip);
		this._pagingControlsPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		this._pagingControlsPanel.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
		this._pagingControlsPanel.Margin = new System.Windows.Forms.Padding(0);
		this._pagingControlsPanel.Name = "_pagingControlsPanel";
		this._pagingControlsPanel.Size = new System.Drawing.Size(436, 26);
		this._pagingControlsPanel.TabIndex = 1;
		//
		// _totalRecordsPanel
		//
		this._totalRecordsPanel.AutoSize = true;
		this._totalRecordsPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._totalRecordsPanel.Controls.Add(_label3);
		this._totalRecordsPanel.Controls.Add(this._totalRecordsLabel);
		this._totalRecordsPanel.Margin = new System.Windows.Forms.Padding(0, 0, 6, 0);
		this._totalRecordsPanel.Name = "_totalRecordsPanel";
		this._totalRecordsPanel.TabIndex = 0;
		this._totalRecordsPanel.WrapContents = false;
		//
		// _pageModeToolStrip
		//
		this._pageModeToolStrip.AutoSize = false;
		this._pageModeToolStrip.CanOverflow = false;
		this._pageModeToolStrip.Dock = System.Windows.Forms.DockStyle.None;
		this._pageModeToolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
		this._pageModeToolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { this._pageModeButton });
		this._pageModeToolStrip.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
		this._pageModeToolStrip.Name = "_pageModeToolStrip";
		this._pageModeToolStrip.Padding = new System.Windows.Forms.Padding(0);
		this._pageModeToolStrip.Size = new System.Drawing.Size(35, 21);
		this._pageModeToolStrip.TabIndex = 1;
		this._pageModeToolStrip.TabStop = true;
		//
		// _pageModeButton
		//
		this._pageModeButton.AccessibleName = "Page mode";
		this._pageModeButton.AutoSize = false;
		this._pageModeButton.AutoToolTip = false;
		this._pageModeButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Image;
		this._pageModeButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.Grid;
		this._pageModeButton.Margin = new System.Windows.Forms.Padding(0);
		this._pageModeButton.Name = "_pageModeButton";
		this._pageModeButton.Size = new System.Drawing.Size(35, 21);
		this._pageModeButton.ToolTipText = "Page mode: Manual";
		this._pageModeButton.SelectedIndexChanged += new System.EventHandler(this.PageModeSelectedIndexChanged);
		//
		// _manualPageSizePanel
		//
		this._manualPageSizePanel.AutoSize = true;
		this._manualPageSizePanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._manualPageSizePanel.Controls.Add(this._pageSizeLabel);
		this._manualPageSizePanel.Controls.Add(this._pageSizeUpDown);
		this._manualPageSizePanel.Margin = new System.Windows.Forms.Padding(0);
		this._manualPageSizePanel.Name = "_manualPageSizePanel";
		this._manualPageSizePanel.TabIndex = 2;
		this._manualPageSizePanel.WrapContents = false;
		//
		// _pageNavigationPanel
		//
		this._pageNavigationPanel.AutoSize = true;
		this._pageNavigationPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._pageNavigationPanel.Controls.Add(this._firstPageButton);
		this._pageNavigationPanel.Controls.Add(this._previousPageButton);
		this._pageNavigationPanel.Controls.Add(this._pageNumberBox);
		this._pageNavigationPanel.Controls.Add(this._pageCountLabel);
		this._pageNavigationPanel.Controls.Add(this._nextPageButton);
		this._pageNavigationPanel.Controls.Add(this._lastPageButton);
		this._pageNavigationPanel.Margin = new System.Windows.Forms.Padding(3, 0, 0, 0);
		this._pageNavigationPanel.Name = "_pageNavigationPanel";
		this._pageNavigationPanel.TabIndex = 3;
		this._pageNavigationPanel.WrapContents = false;
		//
		// _lastPageButton
		//
		this._lastPageButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._lastPageButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.MaxArrow;
		this._lastPageButton.Location = new System.Drawing.Point(492, 2);
		this._lastPageButton.Name = "_lastPageButton";
		this._lastPageButton.Size = new System.Drawing.Size(20, 20);
		this._lastPageButton.TabIndex = 12;
		this._lastPageButton.UseVisualStyleBackColor = true;
		this._lastPageButton.Click += new System.EventHandler(this.LastPageButton_Click);
		//
		// _firstPageButton
		//
		this._firstPageButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._firstPageButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.MinArrow;
		this._firstPageButton.Location = new System.Drawing.Point(322, 2);
		this._firstPageButton.Name = "_firstPageButton";
		this._firstPageButton.Size = new System.Drawing.Size(20, 20);
		this._firstPageButton.TabIndex = 11;
		this._firstPageButton.UseVisualStyleBackColor = true;
		this._firstPageButton.Click += new System.EventHandler(this.FirstPageButton_Click);
		//
		// _nextPageButton
		//
		this._nextPageButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._nextPageButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.RArrow;
		this._nextPageButton.Location = new System.Drawing.Point(469, 2);
		this._nextPageButton.Name = "_nextPageButton";
		this._nextPageButton.Size = new System.Drawing.Size(20, 20);
		this._nextPageButton.TabIndex = 10;
		this._nextPageButton.UseVisualStyleBackColor = true;
		this._nextPageButton.Click += new System.EventHandler(this.NextPageButton_Click);
		//
		// _pageSizeUpDown
		//
		this._pageSizeUpDown.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
		this._pageSizeUpDown.Increment = new decimal(new int[] {
			1,
			0,
			0,
			0});
		this._pageSizeUpDown.Location = new System.Drawing.Point(158, 3);
		this._pageSizeUpDown.Maximum = new decimal(new int[] {
			9999,
			0,
			0,
			0});
		this._pageSizeUpDown.Minimum = new decimal(new int[] {
			1,
			0,
			0,
			0});
		this._pageSizeUpDown.Name = "_pageSizeUpDown";
		this._pageSizeUpDown.Size = new System.Drawing.Size(62, 20);
		this._pageSizeUpDown.TabIndex = 7;
		this._pageSizeUpDown.Value = new decimal(new int[] {
			100,
			0,
			0,
			0});
		this._pageSizeUpDown.ValueChanged += new System.EventHandler(this.PageSizeUpDown_ValueChanged);
		//
		// _previousPageButton
		//
		this._previousPageButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._previousPageButton.Image = global::Sphere10.Framework.Windows.Forms.Resources.LArrow;
		this._previousPageButton.Location = new System.Drawing.Point(345, 2);
		this._previousPageButton.Name = "_previousPageButton";
		this._previousPageButton.Size = new System.Drawing.Size(20, 20);
		this._previousPageButton.TabIndex = 9;
		this._previousPageButton.UseVisualStyleBackColor = true;
		this._previousPageButton.Click += new System.EventHandler(this.PreviousPageButton_Click);
		//
		// _totalRecordsLabel
		//
		this._totalRecordsLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
		this._totalRecordsLabel.AutoSize = true;
		this._totalRecordsLabel.Location = new System.Drawing.Point(34, 5);
		this._totalRecordsLabel.Name = "_totalRecordsLabel";
		this._totalRecordsLabel.Size = new System.Drawing.Size(13, 14);
		this._totalRecordsLabel.TabIndex = 5;
		this._totalRecordsLabel.Text = "0";
		//
		// label3
		//
		_label3.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
		_label3.AutoSize = true;
		_label3.Location = new System.Drawing.Point(4, 5);
		_label3.Name = "label3";
		_label3.Size = new System.Drawing.Size(32, 14);
		_label3.TabIndex = 4;
		_label3.Text = "Total:";
		//
		// _pageSizeLabel
		//
		this._pageSizeLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)));
		this._pageSizeLabel.AutoSize = true;
		this._pageSizeLabel.Location = new System.Drawing.Point(94, 5);
		this._pageSizeLabel.Name = "_pageSizeLabel";
		this._pageSizeLabel.Size = new System.Drawing.Size(58, 14);
		this._pageSizeLabel.TabIndex = 3;
		this._pageSizeLabel.Text = "Page Size:";
		//
		// _gridContainerPanel
		//
		this._gridContainerPanel.Controls.Add(this._grid);
		this._gridContainerPanel.Dock = System.Windows.Forms.DockStyle.Fill;
		this._gridContainerPanel.Location = new System.Drawing.Point(0, 31);
		this._gridContainerPanel.Margin = new System.Windows.Forms.Padding(0);
		this._gridContainerPanel.Name = "_gridContainerPanel";
		this._gridContainerPanel.Size = new System.Drawing.Size(524, 244);
		this._gridContainerPanel.TabIndex = 4;
		//
		// label4
		//
		_label4.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
		_label4.AutoEllipsis = true;
		_label4.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
		_label4.Location = new System.Drawing.Point(36, 5);
		_label4.Name = "label4";
		_label4.Size = new System.Drawing.Size(61, 13);
		_label4.TabIndex = 5;
		_label4.Text = "9999999";
		//
		// _deselectToolStripMenuItem
		//
		this._deselectToolStripMenuItem.Name = "_deselectToolStripMenuItem";
		this._deselectToolStripMenuItem.Size = new System.Drawing.Size(118, 22);
		this._deselectToolStripMenuItem.Text = "Deselect";
		this._deselectToolStripMenuItem.Click += new System.EventHandler(this.DeselectToolStripMenuItem_Click);
		//
		// _editToolStripMenuItem
		//
		this._editToolStripMenuItem.Name = "_editToolStripMenuItem";
		this._editToolStripMenuItem.Size = new System.Drawing.Size(118, 22);
		this._editToolStripMenuItem.Text = "&Edit";
		this._editToolStripMenuItem.Click += new System.EventHandler(this.EditToolStripMenuItem_Click);
		//
		// _deleteToolStripMenuItem
		//
		this._deleteToolStripMenuItem.Name = "_deleteToolStripMenuItem";
		this._deleteToolStripMenuItem.Size = new System.Drawing.Size(118, 22);
		this._deleteToolStripMenuItem.Text = "&Delete";
		this._deleteToolStripMenuItem.Click += new System.EventHandler(this.DeleteToolStripMenuItem_Click);
		//
		// _selectionColumnsSeparator
		//
		this._selectionColumnsSeparator.Name = "_selectionColumnsSeparator";
		this._selectionColumnsSeparator.Size = new System.Drawing.Size(115, 6);
		//
		// _selectionColumnsMenuItem
		//
		this._selectionColumnsMenuItem.Name = "_selectionColumnsMenuItem";
		this._selectionColumnsMenuItem.Size = new System.Drawing.Size(118, 22);
		this._selectionColumnsMenuItem.Text = "Columns...";
		this._selectionColumnsMenuItem.ToolTipText = "Choose this table's columns: their order, visibility, width and stretch.";
		this._selectionColumnsMenuItem.Click += new System.EventHandler(this.ColumnsMenuItemClicked);
		//
		// _selectionContextMenuStrip
		//
		this._selectionContextMenuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
			this._deselectToolStripMenuItem,
			this._editToolStripMenuItem,
			this._deleteToolStripMenuItem,
			this._selectionColumnsSeparator,
			this._selectionColumnsMenuItem});
		this._selectionContextMenuStrip.Name = "_selectionContextMenuStrip";
		this._selectionContextMenuStrip.Size = new System.Drawing.Size(119, 70);
		//
		// _pageCountLabel
		//
		this._pageCountLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._pageCountLabel.AutoSize = true;
		this._pageCountLabel.BackColor = System.Drawing.Color.Transparent;
		this._pageCountLabel.Location = new System.Drawing.Point(423, 2);
		this._pageCountLabel.Name = "_pageCountLabel";
		this._pageCountLabel.Size = new System.Drawing.Size(43, 20);
		this._pageCountLabel.TabIndex = 14;
		this._pageCountLabel.Text = "/ 12345";
		this._pageCountLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
		//
		// _searchTextBox
		//
		this._searchTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._searchTextBox.Location = new System.Drawing.Point(399, 3);
		this._searchTextBox.Margin = new System.Windows.Forms.Padding(0, 3, 3, 0);
		this._searchTextBox.Name = "_searchTextBox";
		this._searchTextBox.PlaceHolderText = "Search";
		this._searchTextBox.Size = new System.Drawing.Size(116, 20);
		this._searchTextBox.TabIndex = 2;
		this._searchTextBox.TextChanged += new System.EventHandler(this.SearchTextBox_TextChanged);
		//
		// _pageNumberBox
		//
		this._pageNumberBox.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
		this._pageNumberBox.Location = new System.Drawing.Point(371, 2);
		this._pageNumberBox.Name = "_pageNumberBox";
		this._pageNumberBox.NullText = "1";
		this._pageNumberBox.Size = new System.Drawing.Size(49, 20);
		this._pageNumberBox.TabIndex = 13;
		this._pageNumberBox.Text = "1";
		this._pageNumberBox.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
		this._pageNumberBox.Value = 1;
		this._pageNumberBox.ValueChanged += new System.EventHandler(this.PageNumberBox_ValueChanged);
		//
		// _grid
		//
		this._grid.AutoSize = true;
		this._grid.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
		this._grid.CustomSort = true;
		this._grid.Dock = System.Windows.Forms.DockStyle.Fill;
		this._grid.EnableSort = false;
		this._grid.Location = new System.Drawing.Point(0, 0);
		this._grid.Margin = new System.Windows.Forms.Padding(0);
		this._grid.Name = "_grid";
		this._grid.OptimizeMode = SourceGrid.CellOptimizeMode.ForRows;
		this._grid.SelectionMode = SourceGrid.GridSelectionMode.Row;
		this._grid.Size = new System.Drawing.Size(524, 244);
		this._grid.TabIndex = 5;
		this._grid.TabStop = true;
		this._grid.ToolTipText = "";
		this._grid.MouseClick += new System.Windows.Forms.MouseEventHandler(this.Grid_MouseClick);
		this._grid.MouseDoubleClick += new System.Windows.Forms.MouseEventHandler(this.Grid_MouseDoubleClick);
		this._grid.SizeChanged += new System.EventHandler(this.GridViewportChanged);
		this._grid.Layout += new System.Windows.Forms.LayoutEventHandler(this.GridViewportChanged);
		this._grid.FontChanged += new System.EventHandler(this.GridMetricsChanged);
		this._grid.DpiChangedAfterParent += new System.EventHandler(this.GridMetricsChanged);
		this._grid.FontChanged += new System.EventHandler(this.GridViewportChanged);
		//
		// VisualGrid
		//
		this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
		this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
		this.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
		this.Controls.Add(this._layoutPanel);
		this.Controls.Add(this._initialLoadingCircle);
		this.MinimumSize = new System.Drawing.Size(319, 87);
		this.Name = "VisualGrid";
		this.Size = new System.Drawing.Size(524, 306);
		this.FontChanged += new System.EventHandler(this.GridViewportChanged);
		this.DpiChangedAfterParent += new System.EventHandler(this.GridViewportChanged);
		this._layoutPanel.ResumeLayout(false);
		this._topPanel.ResumeLayout(false);
		this._topPanel.PerformLayout();
		this._bottomPanel.ResumeLayout(false);
		this._bottomPanel.PerformLayout();
		this._pagingControlsPanel.ResumeLayout(false);
		this._pagingControlsPanel.PerformLayout();
		this._totalRecordsPanel.ResumeLayout(false);
		this._totalRecordsPanel.PerformLayout();
		this._pageModeToolStrip.ResumeLayout(false);
		this._pageModeToolStrip.PerformLayout();
		this._manualPageSizePanel.ResumeLayout(false);
		this._manualPageSizePanel.PerformLayout();
		this._pageNavigationPanel.ResumeLayout(false);
		this._pageNavigationPanel.PerformLayout();
		((System.ComponentModel.ISupportInitialize)(this._pageSizeUpDown)).EndInit();
		this._gridContainerPanel.ResumeLayout(false);
		this._gridContainerPanel.PerformLayout();
		this._selectionContextMenuStrip.ResumeLayout(false);
		this.ResumeLayout(false);
	}
}
