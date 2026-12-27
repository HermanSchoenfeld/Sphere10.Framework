// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Windows.Forms.SourceGrid;
using Sphere10.Framework.Windows.Forms.SourceGrid.Cells;

namespace Sphere10.Framework.Windows.Forms;

// Owns row/cell selection, input gestures and row context menus.
// Binding reconciles published instances through this same selection state.
public partial class VisualGrid {
	#region Events

	[Category("Behavior")]
	public event EventHandlerEx<VisualGrid, object> EntitySelected;

	[Category("Behavior")]
	public event EventHandlerEx<VisualGrid, object> EntityDeselected;

	/// <summary>Reports a focused native cell, including a column change within the same selected row.</summary>
	[Category("Behavior")]
	public event EventHandlerEx<VisualGrid> SelectedCellChanged;

	/// <summary>Reports the configured source's completed visible-selection reconciliation.</summary>
	[Category("Behavior")]
	public event EventHandlerEx<VisualGrid> SelectionReconciled;

	#endregion

	#region Fields

	private IDictionary<int, object> _rowToEntityMap;

	private ILookup<object, int> _entityToRowLookup;

	private object _selectedEntity;

	private int _selectedRowOnMouseDown = -1;

	private Position _lastClickedCell = Position.Empty;

	private Position _selectedCellPosition = Position.Empty;

	private readonly SourceGrid.Cells.Controllers.MouseSelection _mouseSelectionController = new();

	private ToolStripItem[] _rowCommands = Array.Empty<ToolStripItem>();

	private bool _rowMenuRequestedForRow;

	// Whether the last left click opened the selected row's record, which the double click it begins must not open again
	private bool _lastClickOpenedRecord;

	// The cell the last left click edited in place, which the double click it begins must not edit again: a checkbox would change back
	private Position _lastClickEditedCell = Position.Empty;

	#endregion

	#region Properties

	[Description("A single click toggles row selection. A click on an editable cell edits it as CellEditMode says and keeps its row selected.")]
	[Category("Behavior")]
	[DefaultValue(true)]
	public bool LeftClickToDeselect {
		get;

		set {
			if (field == value)
				return;
			field = value;
			UpdateCellInteraction();
		}
	}

	/// <summary>
	/// What a left click on the row that is already selected does while <see cref="LeftClickToDeselect"/> is on, when it is not a click that
	/// <see cref="CellEditMode"/> edits a cell with. <see cref="VisualGridSelectedRowClick.Edit"/> keeps the row selected and opens its record through
	/// <see cref="EditSelectedEntity"/>. The row menu's Deselect command still clears the selection.
	/// </summary>
	[Description("What a left click on the row that is already selected does when LeftClickToDeselect is enabled and the click does not edit a cell in place: deselect the row, or open its record.")]
	[Category("Behavior")]
	[DefaultValue(VisualGridSelectedRowClick.Deselect)]
	public VisualGridSelectedRowClick SelectedRowClick { get; set; }

	[Description("When clicking a selected row this will deselect that row")]
	[Category("Behavior")]
	[DefaultValue(true)]
	public bool RightClickForContextMenu { get; set; }

	[Description("The Up and Down keys and the mouse wheel select the previous and next row, Page Up and Page Down turn the page (or move a screenful of rows on a single page), and Home and End select the first and last row.")]
	[Category("Behavior")]
	[DefaultValue(true)]
	public bool EnableKeyNavigation { get; set; }

	/// <summary>The optional native menu shown only for a right-click on a column header; its supplying container owns it.</summary>
	[Category("Behavior")]
	[DefaultValue(null)]
	[Description("The menu shown when a column header is right-clicked. Row commands use their separate context menu.")]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
	public ContextMenuStrip HeaderContextMenuStrip { get; set; }

	/// <summary>
	/// Offers a Columns... command when the grid is right-clicked: on a column header, a row or the empty area.
	/// It opens the column editor Options uses, for the columns' order, visibility, manual width and stretch (see <see cref="EditColumnsAsync"/>).
	/// A row's menu lists it after the row commands, and a <see cref="VisualGridConfigurationContextMenu"/> header menu lists it first; another header menu is left as it is.
	/// Off by default.
	/// </summary>
	[Category("Behavior")]
	[DefaultValue(false)]
	[Description("Adds a Columns... command to the grid's right-click menus. It opens the column editor Options uses; a grid bound to its screen's settings saves the result there.")]
	public bool EnableColumnsCommand { get; set; }

	[Description("When selecting a row, selection occurs on mouse up (as opposed to default behavior of mouse down)")]
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool SelectOnMouseUp {
		get;

		set {
			if (field == value)
				return;
			field = value;
			UpdateCellInteraction();
		}
	}

	[Description("Uses reference equality (in place of standard equality) when programatically selecting an entity.")]
	[Category("Behavior")]
	[DefaultValue(false)]
	public bool UseEntityReferenceForLookup { get; set; }

	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public object SelectedEntity {
		get => _rowDetails?.SelectedEntity ?? _selectedEntity;
		set {
			_rowDetails?.ClearSelection();
			if (value == null && _selectedEntity != null) {
				NotifyEntityDeselected(_selectedEntity);
				_selectedEntity = null;
				HighlightSelectedEntity();
				NotifyStateChanged();
				return;
			}

			if (value == _selectedEntity)
				return;

			if (_selectedEntity != null)
				NotifyEntityDeselected(_selectedEntity);

			_selectedEntity = value;
			HighlightSelectedEntity();

			NotifyEntitySelected(_selectedEntity);
			NotifyStateChanged();
		}
	}

	[Browsable(false)]
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public object[] VisibleEntities => _rowToEntityMap.Values.ToArray();

	/// <summary>The last selected native cell column for an actual root entity row; headers, detail spans and descendant selections return null.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public IVisualGridColumn SelectedColumnBinding {
		get {
			var position = _selectedCellPosition;
			return !HasDetailSelection && !position.IsEmpty() && _rowToEntityMap.TryGetValue(position.Row, out var entity) && ReferenceEquals(entity, _selectedEntity)
				&& position.Column >= 0 && position.Column < _columnsBindings.Length ? _columnsBindings[position.Column] : null;
		}
	}

	/// <summary>Optional stable identity for the configured source's visible selection. Null retains off-page selection.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public Func<object, object> VisibleSelectionIdentity {
		get;
		set {
			EnsureDataSourceOwnerThread();
			field = value;
			if (_dataSourceController?.IsBound == true)
				PublishedSelectionIdentity = value;
		}
	}

	/// <summary>Distinguishes an accepted snapshot's selected-instance replacement from a user's row choice.</summary>
	internal bool IsReconcilingSelection { get; private set; }

	internal object SelectedEntityDirect {
		get => _selectedEntity;

		set {
			_selectedEntity = value;
			UpdateDeleteButtonVisibility();
		}
	}

	/// <summary>Optional stable identity of a row. When the resolved selection is not among the published rows (a query that serves fresh instances, such as a hierarchy projection), the published row with the same identity is selected in the same publication rather than after it.</summary>
	internal Func<object, object> PublishedSelectionIdentity { get; set; }

	// A suppressed background read keeps the last committed view usable. Internal selection/commit
	// scopes remain noninteractive; logical refresh admission is independent of native row input.
	private bool CanInteractWithCommittedRows
		=> State == VisualState.Normal
					|| State == VisualState.Loading && _refreshing && (SuppressLoadingIndicator || _sourceNotificationRefreshing) && !_awaitingInitialBinding
					&& _boundDataSource == _dataSource && _boundColumns == _columnsBindings && _crudCapabilities.HasFlag(DataSourceCapabilities.CanRead);

	#endregion

	#region Methods

	// Row commands
	/// <summary>Mirrors existing commands into the row context menu without transferring their ownership.</summary>
	public void SetRowCommands(params ToolStripItem[] commands) {
		Guard.ArgumentNotNull(commands, nameof(commands));
		Guard.Argument(commands.All(command => command != null), nameof(commands), "Row commands must identify real commands.");
		_rowCommands = (ToolStripItem[])commands.Clone();
		ContextMenuStrip = commands.Length == 0 ? null : _rowCommandMenu;
	}

	// A grid that mirrors another grid's columns leaves them to that grid; a schema without stable keys has nothing to edit.
	internal bool CanEditColumns => EnableColumnsCommand && _columnLayoutSource == null && !IsDisposed && !Disposing
		&& _schemaBindings.Any(column => !string.IsNullOrWhiteSpace(column.PreferenceKey));

	// Every Columns menu item runs the edit here, so a failure is reported the same way from each menu.
	internal async Task EditColumnsFromMenuAsync() {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync(() => EditColumnsAsync());
		if (error != null && !IsDisposed && !Disposing)
			await ExceptionDialog.ShowAsync(this, "Columns", error);
	}

	internal void ClearDetailOrRowSelection() {
		_rowDetails?.ClearSelection();
		SelectedEntity = null;
	}

	protected override bool ProcessCmdKey(ref Message message, Keys keyData) {
		if (_grid.ContainsFocus && (_rowCommands.Length > 0 || CanEditColumns) && keyData.IsIn(Keys.Apps, Keys.Shift | Keys.F10)) {
			var selectedRow = _selectedEntity != null && CanInteractWithCommittedRows && _entityToRowLookup.Contains(_selectedEntity);
			var bounds = selectedRow ? _grid.PositionToRectangle(new Position(_entityToRowLookup[_selectedEntity].First(), 0)) : System.Drawing.Rectangle.Empty;
			if (selectedRow && _rowCommands.Length > 0) {
				_rowMenuRequestedForRow = true;
				_rowCommandMenu.Show(_grid, new System.Drawing.Point(bounds.Left, bounds.Bottom));
			} else if (CanEditColumns)
				_columnsMenu.Show(_grid, new System.Drawing.Point(bounds.Left, bounds.Bottom));
			return true;
		}
		return base.ProcessCmdKey(ref message, keyData);
	}

	protected void NotifyEntitySelected(object selectedEntity) {
		UpdateDeleteButtonVisibility();
		if (CanRaiseEvents) {
			OnEntitySelected(selectedEntity);
			EntitySelected?.Invoke(this, selectedEntity);
		}
	}

	protected virtual void OnEntitySelected(object selectedEntity) {
	}

	protected void NotifyEntityDeselected(object deselectedEntity) {
		UpdateDeleteButtonVisibility();
		if (CanRaiseEvents) {
			OnEntityDeselected(deselectedEntity);
			EntityDeselected?.Invoke(this, deselectedEntity);
		}
	}

	protected virtual void OnEntityDeselected(object deselectedEntity) {
	}

	protected internal void NotifySelectionReconciled() {
		OnSelectionReconciled();
		SelectionReconciled?.Invoke(this);
	}

	protected virtual void OnSelectionReconciled() {
	}

	protected void NotifySelectedCellChanged() {
		OnSelectedCellChanged();
		SelectedCellChanged?.Invoke(this);
	}

	protected virtual void OnSelectedCellChanged() {
	}

	private void RowCommandMenuOpening(object sender, CancelEventArgs args) {
		args.Cancel = !_rowMenuRequestedForRow || _selectedEntity == null || _rowCommands.Length == 0;
		_rowMenuRequestedForRow = false;
		if (args.Cancel)
			return;
		foreach (var item in _rowCommandMenu.Items.Cast<ToolStripItem>().ToArray())
			item.Dispose();
		foreach (var command in _rowCommands)
			if (command.Available)
				_rowCommandMenu.Items.Add(ProjectRowCommand(command));
		if (_rowCommandMenu.Items.Count > 0 && CanEditColumns) {
			// The row's own commands come first; the grid's Columns command follows them.
			var columns = new ToolStripMenuItem(_columnsMenuItem.Text) { Name = _columnsMenuItem.Name, ToolTipText = _columnsMenuItem.ToolTipText };
			columns.Click += ColumnsMenuItemClicked;
			_rowCommandMenu.Items.Add(new ToolStripSeparator());
			_rowCommandMenu.Items.Add(columns);
		}
		args.Cancel = _rowCommandMenu.Items.Count == 0;
	}

	private async void ColumnsMenuItemClicked(object sender, EventArgs args) {
		if (CanEditColumns)
			await EditColumnsFromMenuAsync();
	}

	private static ToolStripItem ProjectRowCommand(ToolStripItem command) {
		if (command is ToolStripSeparator)
			return new ToolStripSeparator { Name = command.Name, Enabled = command.Enabled, ToolTipText = command.ToolTipText };
		var item = new ToolStripMenuItem(command.Text, command.Image) { Name = command.Name, Enabled = command.Enabled, ToolTipText = command.ToolTipText };
		if (command is ToolStripButton button)
			item.Checked = button.Checked;
		if (command is ToolStripDropDownItem dropdown && dropdown.HasDropDownItems) {
			foreach (ToolStripItem child in dropdown.DropDownItems)
				if (child.Available)
					item.DropDownItems.Add(ProjectRowCommand(child));
		} else
			item.Click += (_, _) => {
				if (command.Enabled && command.Available)
					command.PerformClick();
			};
		return item;
	}

	/// <summary>
	/// What a double click does once the grid has dealt with selection and in-place editing. Here it opens the selected record through
	/// <see cref="EditSelectedEntity"/>, wherever in the grid the double click was. A grid whose rows are chosen and not opened, such as
	/// the one of a reference picker, overrides it.
	/// </summary>
	/// <param name="entity">The record of the row that was double clicked, or null when the double click was beside the rows, such as on a heading.</param>
	protected virtual Task OnDoubleClicked(object entity) => EditSelectedEntity();

	private async void Grid_MouseDoubleClick(object sender, MouseEventArgs args) {
		var error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(async () => {
			if (!CanInteractWithCommittedRows)
				return;
			var position = _grid.PositionAtPoint(args.Location);
			var entity = !position.IsEmpty() && _rowToEntityMap.TryGetValue(position.Row, out var onRow) ? onRow : null;
			if (LeftClickToDeselect && args.Button == MouseButtons.Left) {
				// The click that began the double click has opened the selected row's record already, or has edited this cell already
				var openedByClick = _lastClickOpenedRecord;
				var editedByClick = !position.IsEmpty() && _lastClickEditedCell == position;
				_lastClickOpenedRecord = false;
				_lastClickEditedCell = Position.Empty;
				if (!editedByClick && !TryStartCellEdit(position) && ToggleRowSelection(args) && !openedByClick)
					await OnDoubleClicked(entity);
			} else if (!LeftClickToDeselect)
				await OnDoubleClicked(entity);
		});
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private async void Grid_MouseDown(object sender, MouseEventArgs args) {
		_rowMenuRequestedForRow = false;
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			_selectedRowOnMouseDown = -1;
			if (!CanInteractWithCommittedRows)
				return;

			var position = _grid.PositionAtPoint(args.Location);
			if (position.IsEmpty() || !_rowToEntityMap.ContainsKey(position.Row))
				return;
			_rowMenuRequestedForRow = args.Button == MouseButtons.Right;

			if (args.Button == MouseButtons.Left)
				_lastClickedCell = position;
			if (args.Button is MouseButtons.Left or MouseButtons.Right)
				_selectedCellPosition = position;
			if (LeftClickToDeselect)
				_grid.Focus(false);

			// Remember the selection before SourceGrid processes the press, regardless of its duration.
			if (args.Button == MouseButtons.Left && _grid.Selection.IsSelectedRow(position.Row))
				_selectedRowOnMouseDown = position.Row;
			if (args.Button == MouseButtons.Right || LeftClickToDeselect && args.Button == MouseButtons.Left && !SelectOnMouseUp)
				_grid.Selection.SelectRow(position.Row, true);
			if (args.Button is MouseButtons.Left or MouseButtons.Right)
				NotifySelectedCellChanged();
		}, out var error);
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private async void Grid_MouseClick(object sender, MouseEventArgs args) {
		if (args.Button == MouseButtons.Left) {
			_lastClickOpenedRecord = false;
			_lastClickEditedCell = Position.Empty;
		}
		if (args.Button == MouseButtons.Left && CanInteractWithCommittedRows && TryHitOutline(args.Location, out var outlineRow)) {
			await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => await SetOutlineExpandedAsync(outlineRow, !Outline.IsOutlineExpanded(outlineRow)),
				error => {
					SystemLog.Logger.Exception(error, "Could not expand an outline row.");
					return true;
				});
			return;
		}
		if (args.Button == MouseButtons.Left && CanChangeRowDetails && _rowDetails?.TryHit(args.Location, out var detailEntity) == true) {
			await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => await _rowDetails.SetExpandedAsync(detailEntity, !_rowDetails.IsExpanded(detailEntity)),
				error => {
					SystemLog.Logger.Exception(error, "Could not expand grid row details.");
					return true;
				});
			return;
		}
		var editRecord = false;
		Tools.Exceptions.ExecuteCapturingException(() => {
			switch (args.Button) {
				case MouseButtons.Left:
					if (LeftClickToDeselect)
						editRecord = ToggleRowSelection(args);
					else if (CellEditMode == VisualGridCellEditMode.ClickCellOfSelectedRow)
						EditCellOfSelectedRow(args);
					break;
				case MouseButtons.Right:
					var position = _grid.PositionAtPoint(args.Location);
					if (CanInteractWithCommittedRows && HeaderContextMenuStrip != null && !position.IsEmpty() && position.Row == 0
						&& _grid.GetCell(position) is SourceGrid.Cells.ColumnHeader && _grid.PositionToRectangle(position).Contains(args.Location)) {
						// Native SourceControl identifies this public grid without retaining a menu-to-grid binding.
						HeaderContextMenuStrip.Show(this, PointToClient(_grid.PointToScreen(args.Location)));
						break;
					}

					var onRow = !position.IsEmpty() && _rowToEntityMap.ContainsKey(position.Row);
					if (_rowCommands.Length == 0 && CanInteractWithCommittedRows && RightClickForContextMenu && onRow && _grid.Selection.IsSelectedRow(position.Row)) {
						_selectionColumnsSeparator.Available = _selectionColumnsMenuItem.Available = CanEditColumns;
						_selectionContextMenuStrip.Show(_grid.PointToScreen(args.Location));
						break;
					}

					// A row with commands opens the row menu, and a selected row the selection menu; both end with Columns.
					if (CanEditColumns && !(onRow && _rowCommands.Length > 0 && CanInteractWithCommittedRows))
						_columnsMenu.Show(this, PointToClient(_grid.PointToScreen(args.Location)));
					break;
			}
		}, out var error);
		// The click on the selected row has kept it selected; its record is opened once SourceGrid has finished with the click.
		if (error == null && editRecord) {
			_lastClickOpenedRecord = true;
			error = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(() => EditSelectedEntity());
		}
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private async void Grid_KeyDown(object sender, KeyEventArgs args) {
		if (EnableKeyNavigation && CanInteractWithCommittedRows && args.Modifiers == Keys.None && args.KeyCode is Keys.Up or Keys.Down) {
			args.Handled = args.SuppressKeyPress = SelectAdjacentRow(args.KeyCode == Keys.Down) || args.Handled;
			return;
		}
		if (EnableKeyNavigation && CanInteractWithCommittedRows && args.Modifiers == Keys.None && args.KeyCode is Keys.PageUp or Keys.PageDown or Keys.Home or Keys.End) {
			args.Handled = args.SuppressKeyPress = true;
			var key = args.KeyCode;
			var navigationError = await Tools.Exceptions.ExecuteCapturingExceptionAsync<Exception>(() => key is Keys.Home or Keys.End
				? SelectBoundaryRowAsync(key == Keys.End)
				: SelectRowOnAdjacentPageAsync(key == Keys.PageDown));
			if (navigationError != null)
				await ExceptionDialog.ShowAsync(this, navigationError);
			return;
		}
		if (IsOutlined && CanInteractWithCommittedRows && args.Modifiers == Keys.None && args.KeyCode is Keys.Left or Keys.Right && _selectedEntity != null
			&& Outline.HasOutlineChildren(_selectedEntity) && Outline.IsOutlineExpanded(_selectedEntity) != (args.KeyCode == Keys.Right)) {
			args.Handled = args.SuppressKeyPress = true;
			await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => await SetOutlineExpandedAsync(_selectedEntity, args.KeyCode == Keys.Right),
				error => {
					SystemLog.Logger.Exception(error, "Could not expand an outline row.");
					return true;
				});
			return;
		}
		if (DetailConfiguration != null && CanChangeRowDetails && args.Modifiers == Keys.None && args.KeyCode is Keys.Left or Keys.Right && _selectedEntity != null) {
			args.Handled = args.SuppressKeyPress = true;
			await Tools.Exceptions.ExecuteCapturingExceptionAsync(async () => await SetRowExpandedAsync(_selectedEntity, args.KeyCode == Keys.Right),
				error => {
					SystemLog.Logger.Exception(error, "Could not change grid row details.");
					return true;
				});
			return;
		}
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			if (!AllowCellEditing || CellsEditOnFocus || args.KeyCode != Keys.F2)
				return;

			var position = _lastClickedCell;
			if (position.IsEmpty() || !_grid.Selection.IsSelectedRow(position.Row)) {
				var row = _grid.Selection.GetSelectionRegion().GetRowsIndex().FirstOrDefault(_rowToEntityMap.ContainsKey, -1);
				if (row < 0)
					return;
				var column = Enumerable.Range(0, _grid.ColumnsCount).FirstOrDefault(index => _grid[row, index]?.Editor?.EnableEdit == true, -1);
				if (column < 0)
					return;
				position = new Position(row, column);
			}
			args.Handled = TryStartCellEdit(position);
			args.SuppressKeyPress = args.Handled;
		}, out var error);
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	// Row selection leaves no focused cell for SourceGrid's own arrow handling, so the keys move the selected row directly.
	private bool SelectAdjacentRow(bool next) {
		var rows = _rowToEntityMap.Keys.OrderBy(row => row).ToArray();
		if (rows.Length == 0)
			return false;
		var current = _selectedEntity != null && _entityToRowLookup.Contains(_selectedEntity) ? _entityToRowLookup[_selectedEntity].First() : -1;
		var index = Array.IndexOf(rows, current);
		var target = index < 0 ? (next ? rows[0] : rows[^1]) : rows[Math.Clamp(index + (next ? 1 : -1), 0, rows.Length - 1)];
		if (target != current)
			SelectRowAndShow(target);
		return true;
	}

	// One notch of the wheel moves the selected row one row. With no row selected the wheel scrolls the grid as usual.
	private void Grid_MouseWheel(object sender, MouseEventArgs args) {
		if (!EnableKeyNavigation || !CanInteractWithCommittedRows || args.Delta == 0 || args is not HandledMouseEventArgs wheel
			|| _selectedEntity == null || !_entityToRowLookup.Contains(_selectedEntity))
			return;
		wheel.Handled = SelectAdjacentRow(args.Delta < 0);
	}

	// Page Up and Page Down turn the page where the grid has pages. On a single page they move the selection by the rows the
	// viewport shows, less one, so the row the selection left stays in view.
	private async Task SelectRowOnAdjacentPageAsync(bool next) {
		// A grid with pages turns one page and stays on the first and the last.
		if (PageMode != VisualGridPageMode.Single && _crudCapabilities.HasFlag(DataSourceCapabilities.CanPage)) {
			var page = (_pageNumber + (next ? 1 : -1)).ClipTo(0, _endPageNumber);
			if (page != _pageNumber)
				await ChangePageKeepingFocusAsync(page);
			return;
		}

		// On a single page, with no row selected, the key selects the first or the last row.
		var rows = _rowToEntityMap.Keys.OrderBy(row => row).ToArray();
		if (rows.Length == 0)
			return;
		var current = _selectedEntity != null && _entityToRowLookup.Contains(_selectedEntity) ? _entityToRowLookup[_selectedEntity].First() : -1;
		var index = Array.IndexOf(rows, current);
		if (index < 0) {
			SelectRowAndShow(next ? rows[0] : rows[^1]);
			return;
		}

		// Otherwise the selection moves by the rows that fit the viewport from the selected row on, less one.
		var available = Math.Max(0, _grid.DisplayRectangle.Height - (_grid.Rows.Count > 0 ? _grid.Rows[0].Height : 0));
		var shown = 0;
		var used = 0;
		for (var position = index; position >= 0 && position < rows.Length; position += next ? 1 : -1) {
			used += Math.Max(1, _grid.Rows[rows[position]].Height);
			if (used > available)
				break;
			shown++;
		}
		var target = rows[Math.Clamp(index + Math.Max(1, shown - 1) * (next ? 1 : -1), 0, rows.Length - 1)];
		if (target != current)
			SelectRowAndShow(target);
	}

	// Home and End select the first and the last row of the whole result, turning to its page first.
	private async Task SelectBoundaryRowAsync(bool last) {
		// A grid with pages shows the first or the last page before its row is selected.
		if (PageMode != VisualGridPageMode.Single && _crudCapabilities.HasFlag(DataSourceCapabilities.CanPage)) {
			var page = last ? _endPageNumber : 0;
			if (page != _pageNumber)
				await ChangePageKeepingFocusAsync(page);
		}
		if (!CanInteractWithCommittedRows || _rowToEntityMap.Count == 0)
			return;
		SelectRowAndShow(last ? _rowToEntityMap.Keys.Max() : _rowToEntityMap.Keys.Min());
	}

	// Turns to a page and returns the focus to the table, which a refresh can take while it loads, so that the next key reaches the table again.
	private async Task ChangePageKeepingFocusAsync(int page) {
		var focused = _grid.ContainsFocus;
		await ChangePageNumberAsync(page);
		if (focused && !IsDisposed && !Disposing && _grid.CanFocus && !_grid.ContainsFocus)
			_grid.Focus();
	}

	// Makes the row the only selected one and scrolls it into view.
	private void SelectRowAndShow(int row) {
		_grid.Selection.ResetSelection(false);
		_grid.Selection.SelectRow(row, true);
		_grid.ShowCell(new Position(row, 0), true);
	}

	// Applies a left click to the row under the pointer: an unselected row is selected, and the selected row is deselected or edited
	// as SelectedRowClick says. Returns true when the click asks for the row's record to be opened, which the caller awaits.
	private bool ToggleRowSelection(MouseEventArgs args) {
		if (!CanInteractWithCommittedRows)
			return false;

		var position = _grid.PositionAtPoint(args.Location);
		if (position.IsEmpty() || !_rowToEntityMap.ContainsKey(position.Row))
			return false;

		if (_selectedRowOnMouseDown != position.Row) {
			// The click selects the row, and edits the cell as well where one click is all that editing takes
			if (CellEditMode != VisualGridCellEditMode.ClickCellDirectly || !EditCellByClick(position))
				_grid.Selection.SelectRow(position.Row, true);
			return false;
		}

		// The row was selected before the click. An editable cell is edited in place, which keeps the row selected
		if (EditCellByClick(position))
			return false;
		if (SelectedRowClick == VisualGridSelectedRowClick.Deselect) {
			_grid.Selection.ResetSelection(false);
			return false;
		}

		// Any other cell opens the record when the grid can.
		return CanEditEntities;
	}

	// Applies a left click in a grid whose clicks do not toggle rows and that edits with a second click: SourceGrid has selected the
	// row, and a click on an editable cell of a row that was selected before the click edits that cell.
	private void EditCellOfSelectedRow(MouseEventArgs args) {
		if (!CanInteractWithCommittedRows)
			return;

		var position = _grid.PositionAtPoint(args.Location);
		if (!position.IsEmpty() && _rowToEntityMap.ContainsKey(position.Row) && _selectedRowOnMouseDown == position.Row)
			EditCellByClick(position);
	}

	// Edits a cell in place for a left click, and remembers the cell for the double click that the click may begin.
	private bool EditCellByClick(Position position) {
		if (!TryStartCellEdit(position))
			return false;
		_lastClickEditedCell = position;
		return true;
	}

	private async void DeselectToolStripMenuItem_Click(object sender, EventArgs args) {
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			ClearDetailOrRowSelection();
			_grid.Selection.ResetSelection(false);
		}, out var error);
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private void InitializeGridSelectionMode() {
		// SourceGrid recreates its selection object even when assigned the same mode.
		// Retain its decorator, region and native focus throughout ordinary refreshes.
		if (_grid.SelectionMode != SourceGrid.GridSelectionMode.Row)
			_grid.SelectionMode = SourceGrid.GridSelectionMode.Row;
		_grid.Selection.EnableMultiSelection = false;
		_grid.Selection.FocusStyle = SourceGrid.FocusStyle.RemoveFocusCellOnLeave;
		_grid.Selection.SelectionChanged -= Grid_Selection_SelectionChanged;
		_grid.Selection.SelectionChanged += Grid_Selection_SelectionChanged;
		_grid.Selection.CellGotFocus -= Grid_Selection_CellGotFocus;
		_grid.Selection.CellGotFocus += Grid_Selection_CellGotFocus;
	}

	private void HighlightSelectedEntity() {
		using (EnterVisualState(VisualState.Selecting)) {
			var desiredRows = _selectedEntity != null && _entityToRowLookup.Contains(_selectedEntity)
				? _entityToRowLookup[_selectedEntity].ToArray() : Array.Empty<int>();
			if (!_grid.Selection.EnableMultiSelection && desiredRows.Length > 1)
				desiredRows = new[] { desiredRows[^1] };
			var selectedRows = _grid.Selection.GetSelectionRegion().GetRowsIndex().ToArray();
			if (!selectedRows.OrderBy(row => row).SequenceEqual(desiredRows.OrderBy(row => row))
				|| desiredRows.Length == 0 && !_grid.Selection.ActivePosition.IsEmpty()) {
				_grid.Selection.ResetSelection(false);
				foreach (var rowNum in desiredRows)
					_grid.Selection.SelectRow(rowNum, true);
			}
			UpdateDeleteButtonVisibility();
		}
	}

	/// <summary>Maps the resolved selection onto the row instance this publication serves, by reference first and then by the owner's identity, so the selected row is painted selected in the same publication.</summary>
	private object MatchPublishedSelection(object selection, IEnumerable<object> published) {
		if (selection == null)
			return null;
		var identity = PublishedSelectionIdentity;
		object match = null;
		foreach (var entity in published) {
			if (ReferenceEquals(entity, selection))
				return selection;
			if (identity != null && match == null && Equals(identity(selection), identity(entity)))
				match = entity;
		}
		return match ?? selection;
	}

	private void CalculateEntityToRowLookup()
		=> _entityToRowLookup = UseEntityReferenceForLookup ? _rowToEntityMap.InverseUsingValueReferenceAsKey() : _rowToEntityMap.Inverse();

	private async void Grid_Selection_SelectionChanged(object sender, SourceGrid.RangeRegionChangedEventArgs args) {
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			if (!CanInteractWithCommittedRows)
				return;

			var selectedRows = _grid.Selection.GetSelectionRegion().GetRowsIndex();
			var entity = selectedRows.Where(_rowToEntityMap.ContainsKey).Select(row => _rowToEntityMap[row]).FirstOrDefault();
			if (entity != null)
				_rowDetails?.ClearSelection();
			if (ReferenceEquals(entity, _selectedEntity))
				return;

			var previousEntity = _selectedEntity;
			_selectedEntity = entity;
			if (previousEntity != null)
				NotifyEntityDeselected(previousEntity);
			if (entity != null)
				NotifyEntitySelected(entity);
			NotifyStateChanged();
		}, out var error);
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	private async void Grid_Selection_CellGotFocus(SourceGrid.Selection.SelectionBase sender, SourceGrid.ChangeActivePositionEventArgs args) {
		Tools.Exceptions.ExecuteCapturingException<Exception>(() => {
			_selectedCellPosition = _grid.Selection.ActivePosition;
			if (SelectedColumnBinding != null)
				NotifySelectedCellChanged();
		}, out var error);
		if (error != null)
			await ExceptionDialog.ShowAsync(this, error);
	}

	#endregion

	#region Inner Types

	/// <summary>Publishes a completed native interaction after SourceGrid finishes its synchronous controllers.</summary>
	private sealed class InputGrid : SourceGrid.Grid {
		/// <summary>Allows ordinary parameterless activation by the native designer.</summary>
		public InputGrid() {
		}

		/// <summary>Groups row replacement and focus changes made by one native press.</summary>
		protected override void OnMouseDown(MouseEventArgs e) {
			using (EnterOwnerUpdateScope()) {
				base.OnMouseDown(e);
			}
		}

		/// <summary>Groups click-driven row selection without changing SourceGrid's callback order.</summary>
		protected override void OnMouseClick(MouseEventArgs e) {
			using (EnterOwnerUpdateScope()) {
				base.OnMouseClick(e);
			}
		}

		/// <summary>Groups the selection and editor activation performed by a double click.</summary>
		protected override void OnMouseDoubleClick(MouseEventArgs e) {
			using (EnterOwnerUpdateScope()) {
				base.OnMouseDoubleClick(e);
			}
		}

		/// <summary>Groups keyboard selection and editor activation until their synchronous work completes.</summary>
		protected override void OnKeyDown(KeyEventArgs e) {
			using (EnterOwnerUpdateScope()) {
				base.OnKeyDown(e);
			}
		}

		// Resolve the actual owner only for input; an unparented designer control has no state to publish.
		private UpdateScope EnterOwnerUpdateScope() {
			for (var parent = Parent; parent != null; parent = parent.Parent)
				if (parent is VisualGrid owner)
					return owner.EnterUpdateScope(FinishedUpdateBehaviour.NotifyStateChanged);
			return default;
		}
	}

	#endregion
}
