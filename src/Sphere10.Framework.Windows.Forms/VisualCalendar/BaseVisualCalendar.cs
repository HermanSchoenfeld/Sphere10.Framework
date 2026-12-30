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
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Sphere10.Framework.Drawing;
using Sphere10.Framework.Windows.Forms.Drawing;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

[ToolboxItem(false)]
public partial class BaseVisualCalendar : UserControlEx {
	public event EventHandlerEx<BaseVisualCalendar, int, int, MouseEventArgs> MouseUpEvent;

	public event EventHandlerEx<BaseVisualCalendar, int, int, MouseEventArgs> MouseDownEvent;

	public event EventHandlerEx<BaseVisualCalendar, int, int, MouseEventArgs> MouseOverEvent;

	public event EventHandlerEx<BaseVisualCalendar, int, int> ClickEvent;

	public event EventHandlerEx<BaseVisualCalendar, int, int> DoubleClickEvent;

	public event EventHandlerEx<BaseVisualCalendar, int, int> SelectionStarted;

	public event EventHandlerEx<BaseVisualCalendar, int, int> Selecting;

	public event EventHandlerEx<BaseVisualCalendar, int, int> SelectionChanged;

	public event EventHandlerEx<BaseVisualCalendar, int, int, int, int> SelectionFinished;

	public event EventHandlerEx<BaseVisualCalendar> SelectionCleared;

	// Appointment fills reach the lightness of the planning grid's pastel cells; text keeps the hue at a readable depth.
	private const float PastelLightness = 0.88f;
	private const float InkLightness = 0.25f;
	private const float OutlineShade = -0.2f;
	private const int CellTextPadding = 8;
	private readonly IDictionary<FontStyle, Font> _appointmentFonts;
	private BaseVisualCalendarViewModel _viewModel;
	// The heading row is two lines high, so a column's name that is wider than its column continues on the second line
	private readonly SourceGrid.Cells.Views.Header _columnHeadingView = new() { WordWrap = true };
	// A column with a picture shows it centred above its name
	private readonly SourceGrid.Cells.Views.Header _pictureColumnHeadingView = new() {
		WordWrap = true,
		ImageAlignment = ContentAlignment.TopCenter,
		TextAlignment = ContentAlignment.TopCenter
	};
	private Tuple<int, int, DateTime, Point> _lastMouseDown;
	private Tuple<int, int, DateTime, Point> _lastMouseUp;
	private Tuple<int, int, DateTime, Point> _lastMouseOver;
	private Tuple<int, int, DateTime, Point> _lastMouseClick;
	private Tuple<int, int, DateTime, Point> _lastMouseDoubleClick;
	internal Tuple<int, int> SelectionStart;
	internal Tuple<int, int> SelectionEnd;
	internal GridSelectingState SelectState;
	private readonly IDictionary<Tuple<int, int>, Tuple<SourceGrid.Cells.Cell, CellViewModel>> _cellDisplays;

	public BaseVisualCalendar() {
		CanResize = true;
		HasRowHeaders = true;
		HasColHeaders = true;
		SoftenAppointmentColors = true;
		AppointmentBorderLine = new BorderLine {
			Color = Color.Black,
			DashStyle = System.Drawing.Drawing2D.DashStyle.Solid,
			Padding = 0,
			Width = 1
		};

		MaxColumnWidth = 400;
		MinColumnWidth = 100;
		RowHeaderColumnWidth = 40;
		DistanceMovedToInitiateDragging = 12;
		_appointmentFonts = new Dictionary<FontStyle, Font>();
		InitializeComponent();

		// Grid lines and the selected outline reuse SourceGrid's own cell border and selection border.
		HorizontalBorderLine = SourceGrid.Cells.Views.ViewBase.DefaultBorder.Bottom;
		VerticalBorderLine = SourceGrid.Cells.Views.ViewBase.DefaultBorder.Right;
		SelectedAppointmentBorderLine = _grid.Selection is SourceGrid.Selection.SelectionBase selection ? selection.Border.Top : new BorderLine(Color.Black, 2);
		_grid.Cursor = null;
		_viewModel = null;
		_cellDisplays = new Dictionary<Tuple<int, int>, Tuple<SourceGrid.Cells.Cell, CellViewModel>>();
		ClearSelection();
	}

	#region Properties

	internal BaseVisualCalendarViewModel ViewModel {
		get => _viewModel;
		set {
			_viewModel = value;
			if (_viewModel != null && !base.DesignMode) {
				ClearSelection();
				BindToViewModel();
			}
		}
	}

	public float DistanceMovedToInitiateDragging {
		get; set;
	}

	public bool HasRowHeaders {
		get; set;
	}

	public bool HasColHeaders {
		get; set;
	}

	public virtual bool CanResize {
		get; set;
	}

	/// <summary>The line below each free time slot. Defaults to the SourceGrid cell grid line.</summary>
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
	public BorderLine HorizontalBorderLine {
		get; set;
	}

	/// <summary>The line between columns of free time slots. Defaults to the SourceGrid cell grid line.</summary>
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
	public BorderLine VerticalBorderLine {
		get; set;
	}

	/// <summary>The outline of the selected appointment. Defaults to the SourceGrid selection border.</summary>
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
	public BorderLine SelectedAppointmentBorderLine {
		get; set;
	}

	/// <summary>The outline of an appointment. Its colour is derived from the appointment colour while <see cref="SoftenAppointmentColors"/> is set.</summary>
	[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
	public BorderLine AppointmentBorderLine {
		get; set;
	}

	/// <summary>
	/// Draws each appointment with a pastel fill, a text colour and an outline derived from its colour, as the SourceGrid planning grid does.
	/// When false, the appointment colour fills the cells unchanged.
	/// </summary>
	[DefaultValue(true)]
	public bool SoftenAppointmentColors {
		get; set;
	}

	/// <summary>The look of the appointments and free time slots. Changing it redraws the calendar.</summary>
	/// <remarks><see cref="SoftenAppointmentColors"/> applies to the pastel style only. Override <see cref="GetAppointmentFillColor"/>,
	/// <see cref="GetAppointmentTextColor"/>, <see cref="GetAppointmentBorderLine"/> and the free-slot line methods for a look of your own.</remarks>
	[Category("Appearance"), DefaultValue(VisualCalendarStyle.Pastel), Description("The look of the appointments and free time slots.")]
	public VisualCalendarStyle Style {
		get => field;
		set {
			if (field == value)
				return;
			field = value;
			if (ViewModel != null && !DesignMode)
				BindToViewModel();
		}
	}

	public int MaxColumnWidth {
		get; set;
	}

	public int MinColumnWidth {
		get; set;
	}

	/// <summary>The width of each of the two row header columns (hours and minutes), in logical pixels (96 DPI) that scale with the display.</summary>
	public int RowHeaderColumnWidth {
		get; set;
	}

	#endregion

	public virtual bool IsCellSelected(int col, int row) {
		if (!SelectState.IsIn(GridSelectingState.None, GridSelectingState.Dragging)) {
			if ((SelectionStart.Item1 <= col && col <= SelectionEnd.Item1 &&
				 SelectionStart.Item2 <= row && row <= SelectionEnd.Item2) ||
				(SelectionEnd.Item1 <= col && col <= SelectionStart.Item1 &&
				 SelectionEnd.Item2 <= row && row <= SelectionStart.Item2))
				return true;
		}
		return false;
	}

	public virtual void EndDragging() => SelectState = GridSelectingState.None;

	// Selection
	public virtual void ClearSelection() {
		var changed = SelectState != GridSelectingState.None || SelectionStart != null || SelectionEnd != null;
		SelectState = GridSelectingState.None;
		SelectionStart = null;
		SelectionEnd = null;
		_grid.Selection.ResetSelection(false);
		FireSelectionCleared();
		if (changed)
			NotifyStateChanged();
	}

	public virtual bool AcceptSelection(Tuple<int, int> selectionStart, Tuple<int, int> selectionEnd) => true;

	public new virtual bool CanSelect(int col, int row) {
		if (col < 0 || row < 0)
			return false;

		switch (SelectState) {
			case GridSelectingState.Selecting:
				// check1 = can only select empty cells
				// check2 = can only select cells within a single column
				// check3 = selection must be continuous

				var check1 = ViewModel.GetCellDisplay(col, row).Traits.HasFlag(CellTraits.Empty);
				var check2 = SelectionEnd.Item1 == col;
				var check3 = Math.Abs(SelectionEnd.Item2 - row) == 1;

				return check1 && check2 && check3;

			default:
				// check1 = can only select empty cells
				return ViewModel.GetCellDisplay(col, row).Traits.HasFlag(CellTraits.Empty);
		}
	}

	#region Drag-n-drop

	public virtual bool CanDragCell(int col, int row) => false;

	public virtual void BeginDragging(int col, int row, Point mouseLocation) {
	}

	/// <summary>Returns the grid font in the requested style, or null for the grid font itself. The control owns the styled fonts.</summary>
	internal Font GetAppointmentFont(FontStyle style) {
		if (style == FontStyle.Regular)
			return null;
		if (!_appointmentFonts.TryGetValue(style, out var font)) {
			font = new Font(_grid.Font, style);
			_appointmentFonts.Add(style, font);
		}
		return font;
	}

	#endregion

	#region Cell Methods

	internal void RedrawCell(int col, int row) {
		TransformModelToGrid(ref col, ref row);
		_grid.InvalidateCell(new SourceGrid.Position(row, col));
	}

	internal void RedrawCell(SourceGrid.Cells.Cell cell) {
		var gridCol = cell.Column.Index;
		var gridRow = cell.Row.Index;
		TransformGridToModel(ref gridCol, ref gridRow);
		RedrawCell(gridCol, gridRow);
	}

	internal Tuple<SourceGrid.Cells.Cell, CellViewModel> GetCell(int col, int row) => _cellDisplays[Tuple.Create(col, row)];

	#endregion

	#region Event Triggers

	internal void FireMouseDown(int col, int row, MouseEventArgs mouseEvent) {
		var now = DateTime.Now;
		OnCellMouseDown(col, row, mouseEvent);
		if (MouseDownEvent != null)
			MouseDownEvent(this, col, row, mouseEvent);
		_lastMouseDown = Tuple.Create(col, row, now, mouseEvent.Location);
	}

	internal void FireMouseUp(int col, int row, MouseEventArgs mouseEvent) {
		var now = DateTime.Now;
		OnCellMouseUp(col, row, mouseEvent);
		if (MouseUpEvent != null)
			MouseUpEvent(this, col, row, mouseEvent);
		_lastMouseUp = Tuple.Create(col, row, now, mouseEvent.Location);
	}

	internal void FireMouseEnter(int col, int row) {
	}

	internal void FireMouseLeave(int col, int row) {
	}

	internal void FireMouseMove(int col, int row, MouseEventArgs mouseEvent) {
		var now = DateTime.Now;
		OnCellMouseMoved(col, row, mouseEvent);
		if (MouseOverEvent != null)
			MouseOverEvent(this, col, row, mouseEvent);
		_lastMouseOver = Tuple.Create(col, row, now, mouseEvent.Location);
	}

	internal void FireClick(int col, int row) {
		OnCellClick(col, row);
		if (ClickEvent != null)
			ClickEvent(this, col, row);
		_lastMouseClick = _lastMouseDown;
	}

	internal void FireDoubleClick(int col, int row) {
		OnCellDoubleClick(col, row);
		if (DoubleClickEvent != null)
			DoubleClickEvent(this, col, row);
		_lastMouseDoubleClick = _lastMouseUp;
	}

	internal void FireSelectingStarted(int col, int row) {
		OnSelectingStarted(col, row);
		if (SelectionStarted != null)
			SelectionStarted(this, col, row);
	}

	internal void FireSelecting(int col, int row) {
		OnSelecting(col, row);
		if (Selecting != null)
			Selecting(this, col, row);
	}

	internal void FireSelectionChanged(int col, int row) {
		OnSelectionChanged(col, row);
		if (SelectionChanged != null)
			SelectionChanged(this, col, row);
	}

	internal void FireSelectionFinished(int startCol, int startRow, int endCol, int endRow) {
		using var update = EnterUpdateScope(FinishedUpdateBehaviour.NotifyStateChanged);
		OnSelectingFinished(startCol, startRow, endCol, endRow);
		if (SelectionFinished != null)
			SelectionFinished(this, startCol, startRow, endCol, endRow);
		NotifyStateChanged();
	}

	internal void FireSelectionCleared() {
		OnSelectionCleared();
		if (SelectionCleared != null)
			SelectionCleared(this);
	}

	internal void TransformGridToModel(ref int gridCol, ref int gridRow) {
		if (HasColHeaders)
			gridRow = gridRow - 1;
		if (HasRowHeaders)
			gridCol = gridCol - 2;
	}

	internal void TransformModelToGrid(ref int col, ref int row) {
		if (HasColHeaders)
			row = row + 1;
		if (HasRowHeaders)
			col = col + 2;
	}

	#endregion

	/// <summary>Reports completed visual-calendar gestures instead of the internal grid's intermediate selection.</summary>
	protected override bool ShouldObserveChildStateChanges(Control child) => false;

	#region Binding

	protected virtual void BindToViewModel() {
		using var update = EnterUpdateScope(FinishedUpdateBehaviour.DoNothing);
		ClearSelection();
		if (ViewModel == null) {
			_grid.Redim(0, 0);
			return;
		}
		var dataSourceRowCount = ViewModel.GetRowCount();
		var dataSourceColCount = ViewModel.GetColumnCount();
		var colIndexOffset = HasRowHeaders ? 2 : 0;
		var rowIndexOffset = HasColHeaders ? 1 : 0;

		_grid.Redim(dataSourceRowCount + rowIndexOffset, dataSourceColCount + colIndexOffset);
		_grid.FixedRows = rowIndexOffset;
		_grid.FixedColumns = colIndexOffset;

		// Rows follow the grid font so text has the planning grid's breathing room at every DPI; the header holds two lines.
		var lineHeight = _grid.Font.Height;
		for (var index = 0; index < _grid.RowsCount; index++)
			_grid.Rows[index].Height = lineHeight + CellTextPadding;
		if (HasColHeaders)
			_grid.Rows[0].Height = 2 * lineHeight + CellTextPadding + GetColumnHeaderPictureHeight(dataSourceColCount);

		var (minColumnWidth, maxColumnWidth) = GetColumnWidthLimits(dataSourceColCount);
		for (var index = 0; index < _grid.ColumnsCount; index++) {
			if (maxColumnWidth > 0)
				_grid.Columns[index].MaximalWidth = maxColumnWidth;
			if (minColumnWidth > 0)
				_grid.Columns[index].MinimalWidth = minColumnWidth;
			_grid.Columns[index].AutoSizeMode = SourceGrid.AutoSizeMode.EnableStretch;
			// A column kept from the last binding starts again from its narrowest width, so the stretch shares the room evenly.
			// Without this a column widened while a search showed few columns stays that wide when the search is cleared.
			_grid.Columns[index].Width = minColumnWidth > 0 ? minColumnWidth : _grid.DefaultWidth;
		}
		var rowHeaders = (
			from rowNumber in Enumerable.Range(0, dataSourceRowCount)
			select ViewModel.GetRowHeaderText(rowNumber)
		).ToLookup(x => x.Item1, x => x.Item2);

		if (HasRowHeaders) {
			for (var i = 0; i < _grid.RowsCount; i++)
				_grid[i, 0] = _grid[i, 1] = null;

			_grid[0, 0] = new SourceGrid.Cells.Header(GetPeriodCaption());
			_grid[0, 0].ColumnSpan = 2;

			_grid.Columns[0].AutoSizeMode = SourceGrid.AutoSizeMode.None;
			_grid.Columns[0].MinimalWidth = 0;
			_grid.Columns[0].MaximalWidth = RowHeaderPixels;
			_grid.Columns[0].Width = RowHeaderPixels;

			_grid.Columns[1].AutoSizeMode = SourceGrid.AutoSizeMode.None;
			_grid.Columns[1].MinimalWidth = 0;
			_grid.Columns[1].MaximalWidth = RowHeaderPixels;
			_grid.Columns[1].Width = RowHeaderPixels;

			// Like the planning grid, an hour spans its slot rows beside their minutes; whole-hour slots read as one time.
			var wholeHourSlots = ViewModel.TimeView != TimePeriodType.Monthly && rowHeaders.All(rowHeader => rowHeader.Count() == 1);
			var rowIndex = rowIndexOffset;
			foreach (var rowHeader in rowHeaders) {
				if (ViewModel.TimeView == TimePeriodType.Monthly) {
					// The caption above already names the month, so each row shows its day alone.
					foreach (var day in rowHeader) {
						_grid[rowIndex, 0] = new SourceGrid.Cells.RowHeader(day) { ColumnSpan = 2 };
						rowIndex++;
					}
					continue;
				}
				if (wholeHourSlots) {
					_grid[rowIndex, 0] = new SourceGrid.Cells.RowHeader($"{rowHeader.Key}:{rowHeader.Single()}") { ColumnSpan = 2 };
					rowIndex++;
					continue;
				}
				_grid[rowIndex, 0] = new SourceGrid.Cells.RowHeader(rowHeader.Key) { RowSpan = rowHeader.Count() };
				foreach (var secondRowHeader in rowHeader) {
					_grid[rowIndex, 1] = new SourceGrid.Cells.RowHeader(secondRowHeader);
					rowIndex++;
				}
			}
		}

		if (HasColHeaders) {
			for (var i = 0 + colIndexOffset; i < _grid.ColumnsCount; i++)
				_grid[0, i] = null;

			// A heading can span further columns, as a day's does over the columns its overlapping appointments need.
			for (var dataColIndex = 0; dataColIndex < dataSourceColCount;) {
				var span = Math.Clamp(_viewModel.GetColumnHeaderSpan(dataColIndex), 1, dataSourceColCount - dataColIndex);
				var picture = _viewModel.GetColumnHeaderImage(dataColIndex);
				_grid[0, dataColIndex + colIndexOffset] = new SourceGrid.Cells.Header(_viewModel.GetColumnHeaderText(dataColIndex)) {
					ColumnSpan = span,
					Image = picture,
					View = picture != null ? _pictureColumnHeadingView : _columnHeadingView
				};
				dataColIndex += span;
			}
		}

		for (var row = 0; row < dataSourceRowCount; row++) {
			for (var col = 0; col < dataSourceColCount; col++) {
				var cellDisplay = _viewModel.GetCellDisplay(col, row);
				var cell = new SourceGrid.Cells.Cell(cellDisplay.Text);
				if (cellDisplay.Traits.HasFlag(CellTraits.Empty))
					BindEmptyCell(cell, cellDisplay, col, row);
				else
					BindCellWithCellDisplay(cell, cellDisplay, col, row);
				_cellDisplays[Tuple.Create(col, row)] = Tuple.Create(cell, cellDisplay);
				cellDisplay.GridCellObject = cell;
				var gridRow = row;
				var gridCol = col;
				TransformModelToGrid(ref gridCol, ref gridRow);
				_grid[gridRow, gridCol] = cell;
			}
		}
		_grid.PerformResize();
	}

	/// <summary>The narrowest and widest a data column may be for the number of columns shown. Zero leaves a limit unset.</summary>
	protected virtual (int Minimum, int Maximum) GetColumnWidthLimits(int columns) => (MinColumnWidth, MaxColumnWidth);

	// The room the heading row gives the tallest column picture above the names, or none when no column has a picture.
	private int GetColumnHeaderPictureHeight(int columnCount) {
		var tallest = 0;
		for (var column = 0; column < columnCount; column++)
			tallest = Math.Max(tallest, _viewModel.GetColumnHeaderImage(column)?.Height ?? 0);
		return tallest > 0 ? tallest + CellTextPadding / 2 : 0;
	}

	/// <summary>The width left for data columns beside the time column.</summary>
	protected int DataColumnsWidth => Math.Max(0, _grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - SystemInformation.Border3DSize.Width * 2 - (HasRowHeaders ? 2 * RowHeaderPixels : 0));

	// The row header width at this control's DPI.
	private int RowHeaderPixels => LogicalToDeviceUnits(RowHeaderColumnWidth);

	protected virtual void BindEmptyCell(SourceGrid.Cells.Cell cell, CellViewModel cellDisplay, int col, int row) {
		cell.View = new EmptyCellView(this);
		cell.AddController(new EmptyCellController(this));
	}

	protected virtual void BindCellWithCellDisplay(SourceGrid.Cells.Cell cell, CellViewModel cellDisplay, int col, int row)
		=> cell.View = new CellView(this, cellDisplay);

	/// <summary>The two-line caption above the time column: the date and weekday, or the month and year in the monthly view.</summary>
	protected virtual string GetPeriodCaption() {
		var start = ViewModel.TimePeriodStart;
		return ViewModel.TimeView == TimePeriodType.Monthly
			? $"{FitPeriodCaptionLine($"{start:MMMM}", $"{start:MMM}")}{Environment.NewLine}{start:yyyy}"
			: $"{start.ToShortDateString()}{Environment.NewLine}{FitPeriodCaptionLine($"{start:dddd}", $"{start:ddd}")}";
	}

	/// <summary>A line of the period caption in full, or its short form when the full one is wider than the time column.</summary>
	protected string FitPeriodCaptionLine(string full, string abbreviated)
		=> TextRenderer.MeasureText(full, _grid.Font).Width <= 2 * RowHeaderPixels - CellTextPadding ? full : abbreviated;

	#endregion

	/// <summary>The background of an appointment cell, lightened to a pastel tint of the appointment colour.</summary>
	protected internal virtual Color GetAppointmentFillColor(CellViewModel cellDisplay) {
		var color = cellDisplay.BackColor;
		switch (Style) {
			case VisualCalendarStyle.Solid:
				return color;
			case VisualCalendarStyle.Outline:
				return SystemColors.Window;
			case VisualCalendarStyle.Pastel when !SoftenAppointmentColors:
				return color;
			default:
				return Pastel(color);
		}
	}

	/// <summary>The text of an appointment cell, darkened from the appointment colour so the hue stays recognisable.</summary>
	protected internal virtual Color GetAppointmentTextColor(CellViewModel cellDisplay) {
		var color = cellDisplay.BackColor;
		switch (Style) {
			case VisualCalendarStyle.Solid:
				// Perceived brightness decides which of black and white reads on the appointment's own color.
				return (color.R * 299 + color.G * 587 + color.B * 114) / 1000 >= 150 ? Color.Black : Color.White;
			case VisualCalendarStyle.Pastel when !SoftenAppointmentColors:
				return cellDisplay.TextColor;
			default:
				return Ink(color);
		}
	}

	/// <summary>The outline of an unselected appointment, tinted from its fill.</summary>
	protected internal virtual BorderLine GetAppointmentBorderLine(CellViewModel cellDisplay) {
		var line = AppointmentBorderLine;
		switch (Style) {
			case VisualCalendarStyle.Solid:
				line.Color = cellDisplay.BackColor.GetShade(-0.35f);
				break;
			case VisualCalendarStyle.Outline:
				line.Color = Ink(cellDisplay.BackColor);
				line.Width = Math.Max(2, line.Width);
				break;
			case VisualCalendarStyle.Minimal:
				return BorderLine.NoBorder;
			default:
				if (SoftenAppointmentColors)
					line.Color = GetAppointmentFillColor(cellDisplay).GetShade(OutlineShade);
				break;
		}
		return line;
	}

	/// <summary>The line below a free time slot.</summary>
	protected internal virtual BorderLine GetFreeSlotHorizontalLine()
		=> Style == VisualCalendarStyle.Minimal ? new BorderLine(Color.FromArgb(226, 226, 226), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot } : HorizontalBorderLine;

	/// <summary>The line to the right of a free time slot.</summary>
	protected internal virtual BorderLine GetFreeSlotVerticalLine() => Style == VisualCalendarStyle.Minimal ? BorderLine.NoBorder : VerticalBorderLine;

	private static Color Pastel(Color color) {
		var lightness = color.GetBrightness();
		return lightness >= PastelLightness ? color : color.GetShade((PastelLightness - lightness) / (1 - lightness));
	}

	private static Color Ink(Color color) {
		var lightness = color.GetBrightness();
		return lightness <= InkLightness ? color : color.GetShade(-(lightness - InkLightness) / lightness);
	}

	protected override void OnFontChanged(EventArgs args) {
		base.OnFontChanged(args);
		ReleaseAppointmentFonts();
		if (ViewModel != null && !DesignMode)
			BindToViewModel();
	}

	private void ReleaseAppointmentFonts() {
		foreach (var font in _appointmentFonts.Values)
			font.Dispose();
		_appointmentFonts.Clear();
	}

	#region Mouse

	protected virtual async void OnCellMouseDown(int col, int row, MouseEventArgs mouseEvent) {
		try {
			switch (SelectState) {
				case GridSelectingState.None:
				case GridSelectingState.Selected:
					if (CanSelect(col, row)) {
						SelectState = GridSelectingState.Selecting;
						SelectionStart = Tuple.Create(col, row);
						SelectionEnd = SelectionStart;
						FireSelectingStarted(col, row);
						FireSelecting(col, row);
					}
					break;
				case GridSelectingState.Selecting:
				default:
					break;
			}
		} catch (Exception error) {
			SystemLog.Exception(error);
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	protected virtual async void OnCellMouseUp(int col, int row, MouseEventArgs mouseEvent) {
		try {
			const bool allowMultiColumnSelect = false;
			switch (SelectState) {
				case GridSelectingState.Selecting:
					col = allowMultiColumnSelect ? col : SelectionStart.Item1;
					if (CanSelect(col, row))
						SelectionEnd = Tuple.Create(col, row);
					if (AcceptSelection(SelectionStart, SelectionEnd)) {
						SelectState = GridSelectingState.Selected;
						FireSelectionChanged(col, row);
						FireSelectionFinished(SelectionStart.Item1, SelectionStart.Item2, col, row);
					} else {
						ClearSelection();
						FireSelectionFinished(SelectionStart.Item1, SelectionStart.Item2, col, row);
					}
					break;
				case GridSelectingState.Selected:
				case GridSelectingState.None:
				default:
					break;
			}
		} catch (Exception error) {
			SystemLog.Exception(error);
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	protected virtual async void OnCellMouseMoved(int col, int row, MouseEventArgs mouseEvent) {
		try {
			const bool allowMultiColumnSelect = false;
			switch (SelectState) {
				case GridSelectingState.Selecting:
					col = allowMultiColumnSelect ? col : SelectionStart.Item1;
					if (CanSelect(col, row))
						SelectionEnd = Tuple.Create(col, row);
					FireSelecting(SelectionEnd.Item1, SelectionEnd.Item2);
					break;
				default:
					if (_lastMouseDown != null) {
						if (mouseEvent.Button.HasFlag(MouseButtons.Left) &&
							_grid.PointToClient(Cursor.Position).DistanceTo(_lastMouseDown.Item4) >= DistanceMovedToInitiateDragging &&
							CanDragCell(_lastMouseDown.Item1, _lastMouseDown.Item2)
						   )
							BeginDragging(_lastMouseDown.Item1, _lastMouseDown.Item2, _lastMouseDown.Item4);
					}
					break;
			}
		} catch (Exception error) {
			SystemLog.Exception(error);
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	protected virtual void OnCellClick(int col, int row) {
	}

	protected virtual void OnCellDoubleClick(int col, int row) {
	}

	#endregion

	protected virtual void OnSelectingStarted(int col, int row) {
	}

	protected virtual void OnSelecting(int col, int row) {
		int startGridCol = SelectionStart.Item1, startGridRow = SelectionStart.Item2, endGridCol = SelectionEnd.Item1, endGridRow = SelectionEnd.Item2;
		TransformModelToGrid(ref startGridCol, ref startGridRow);
		TransformModelToGrid(ref endGridCol, ref endGridRow);
		_grid.Selection.ResetSelection(false);
		_grid.Selection.SelectRange(
new SourceGrid.CellRange(startGridRow, startGridCol, endGridRow, endGridCol), true);
	}

	protected virtual void OnSelectionChanged(int col, int row) {
	}

	protected virtual void OnSelectingFinished(int startCol, int startRow, int endCol, int endRow) {
	}

	protected virtual void OnSelectionCleared() {
	}
}
