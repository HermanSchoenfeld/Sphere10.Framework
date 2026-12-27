// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sphere10.Framework.Windows.Forms.SourceGrid;
using Tools;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

[ToolboxItem(true)]
public class VisualCalendar : BaseVisualCalendar {
	public event EventHandlerEx<VisualCalendarFreeRegionSelected> VisualCalendarFreeRegionSelected;

	public event EventHandlerEx<AppointmentEvent> AppointmentSelected;

	public event EventHandlerEx<AppointmentEvent> AppointmentDoubleClicked;

	public event EventHandlerEx<AppointmentEvent> AppointmentDeselected;

	public event EventHandlerEx<AppointmentEvent> AppointmentResizingStarted;

	public event EventHandlerEx<AppointmentResizingEvent> AppointmentResizing;

	public event EventHandlerEx<AppointmentResizingFinishedEvent> AppointmentResizingFinished;

	public event EventHandlerEx<AppointmentDragStartingEvent> AppointmentDragStarting;

	public event EventHandlerEx<AppointmentDraggingEvent> AppointmentDragging;

	public event EventHandlerEx<AppointmentDraggedEvent> AppointmentDragged;

	public event EventHandlerEx<AppointmentDropStartingEvent> AppointmentDropStarting;

	public event EventHandlerEx<AppointmentDropEvent> AppointmentDrop;

	private AppointmentViewModel _selectedAppointment;
	private IVisualCalendarDataSource _dataSource;
	private Tuple<int, int> _resizingStart;
	private Tuple<int, int> _resizingEnd;
	private bool _resizing;
	private ResizedAppointmentBorder _resizingBorder;
	private TimePeriodType _timePeriodType;
	private DateTime _timePeriodStart;
	private VisualCalendarViewModelFilter _columnFilter;
	private VisualCalendarView _view;
	private TimePeriodType _slotPeriodType;
	private DayOfWeek _firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
	private int _refreshGeneration;
	private const int DragFrameThickness = 4;

	public VisualCalendar()
		: this(new DataSourceToViewModelConverter()) {
	}

	protected VisualCalendar(DataSourceToViewModelConverter viewModelGenerator) {
		_dataSource = null;
		_timePeriodType = _slotPeriodType = TimePeriodType.DailyHourly;
		_timePeriodStart = DateTime.Now.ToMidnight();
		_columnFilter = VisualCalendarViewModelFilter.All;
		ViewModelGenerator = viewModelGenerator;
		_resizing = false;
		base.AllowDrop = true;
		base.GiveFeedback += ResourceCalendar_DragGiveFeedback;
		base.DragEnter += ResourceCalendar_DragEnter;
		base.DragLeave += ResourceCalendar_DragLeave;
		base.DragOver += ResourceCalendar_DragOver;
		base.DragDrop += ResourceCalendar_DragDrop;
	}

	#region Properties

	public override bool CanResize {
		get {
			switch (TimePeriodType) {
				case TimePeriodType.Monthly:
					return false;
				default:
					return base.CanResize;
			}
		}
		set => base.CanResize = value;
	}

	public virtual IVisualCalendarDataSource DataSource {
		get => _dataSource;
		set {
			_dataSource = value;
			RefreshFromDataSource();
		}
	}

	public Appointment SelectedAppointment {
		get {
			if (_selectedAppointment != null)
				return _selectedAppointment.AppointmentDataObject;
			return null;
		}
	}

	protected DataSourceToViewModelConverter ViewModelGenerator {
		get; set;
	}

	public new virtual VisualCalendarViewModel ViewModel {
		get => base.ViewModel as VisualCalendarViewModel;
		set {
			base.ViewModel = value; // base will bind
		}
	}

	public virtual DateTime TimePeriodStart => _timePeriodStart;

	/// <summary>Whether the calendar shows a day, a week or a month. A day and a month have a column for each of the data source's columns;
	/// a week has a column for each day. Changing it keeps the date and the row size.</summary>
	[Category("Appearance"), DefaultValue(VisualCalendarView.Day), Description("Whether the calendar shows a day, a week or a month.")]
	public virtual VisualCalendarView View {
		get => _view;
		set => SetView(value, _timePeriodStart);
	}

	/// <summary>The day a week starts on. It defaults to the current culture's.</summary>
	[Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
	public DayOfWeek FirstDayOfWeek {
		get => _firstDayOfWeek;
		set {
			_firstDayOfWeek = value;
			if (_view == VisualCalendarView.Week)
				SetView(_view, _timePeriodStart);
		}
	}

	public virtual TimePeriodType TimePeriodType => _timePeriodType;

	public virtual VisualCalendarViewModelFilter ColumnFilter {
		get => _columnFilter;
		set {
			_columnFilter = value;
			if (ViewModel != null) {
				ViewModel.ColumnFilter = _columnFilter;
				BindToViewModel();
			}
		}
	}

	#endregion

	/// <summary>Shows the day, week or month that contains a date. The time-of-day views keep the current row size.</summary>
	public void SetView(VisualCalendarView view, DateTime date) {
		_view = view;
		ApplyTimePeriod(view == VisualCalendarView.Month ? TimePeriodType.Monthly : _slotPeriodType, date);
	}

	/// <summary>Shows the day, week or month that contains a date, laying it out from the data source on a worker as
	/// <see cref="RefreshFromDataSourceAsync"/> does. The period properties change at once; the calendar keeps showing the previous
	/// period until the new one is ready. Call it on the UI thread.</summary>
	public Task SetViewAsync(VisualCalendarView view, DateTime date, CancellationToken cancellationToken = default) {
		_view = view;
		return SelectTimePeriod(view == VisualCalendarView.Month ? TimePeriodType.Monthly : _slotPeriodType, date) ? RefreshFromDataSourceAsync(cancellationToken) : Task.CompletedTask;
	}

	/// <summary>Shows a period by its row size: a month for the monthly size, otherwise the day or week in view.</summary>
	public void SetTimePeriod(TimePeriodType timePeriodTime, DateTime startTime) {
		if (timePeriodTime == TimePeriodType.Monthly)
			_view = VisualCalendarView.Month;
		else if (_view == VisualCalendarView.Month)
			_view = VisualCalendarView.Day;
		ApplyTimePeriod(timePeriodTime, startTime);
	}

	private void ApplyTimePeriod(TimePeriodType timePeriodTime, DateTime startTime) {
		if (SelectTimePeriod(timePeriodTime, startTime))
			RefreshFromDataSource();
	}

	// Takes a period and asks the data source for it; true when the view model must then be read from the data source again.
	private bool SelectTimePeriod(TimePeriodType timePeriodTime, DateTime startTime) {
		if (timePeriodTime != TimePeriodType.Monthly)
			_slotPeriodType = timePeriodTime;
		// A week is shown from its first day, whichever of its days was asked for.
		_timePeriodStart = _view == VisualCalendarView.Week ? startTime.Date.AddDays(-(((int)startTime.DayOfWeek - (int)_firstDayOfWeek + 7) % 7)) : startTime;
		startTime = _timePeriodStart;
		_timePeriodType = timePeriodTime;
		if (DataSource != null) {
			DateTime dataSourceStartTime;
			DateTime dataSourceEndTime;
			switch (timePeriodTime) {
				case TimePeriodType.Monthly:
					dataSourceStartTime = startTime.ToBeginningOfMonth();
					dataSourceEndTime = startTime.ToEndOfMonth();
					break;
				default:
					dataSourceStartTime = startTime.ToMidnight();
					dataSourceEndTime = (_view == VisualCalendarView.Week ? startTime.AddDays(6) : startTime).ToEndOfDay();
					break;
			}
			DataSource.SetTimeRange(dataSourceStartTime, dataSourceEndTime);
			return true;
		}
		if (ViewModel != null) {
			ViewModel.SetTimePeriod(_timePeriodType, _timePeriodStart);
			BindToViewModel();
		}
		return false;
	}

	public void SetTimePeriodType(TimePeriodType timePeriodType) {
		// A week's columns are built for the week, and a change to or from the month changes the view, so both go through the period.
		if (_view == VisualCalendarView.Week || timePeriodType == TimePeriodType.Monthly != (_view == VisualCalendarView.Month)) {
			SetTimePeriod(timePeriodType, _timePeriodStart);
			return;
		}
		if (timePeriodType != TimePeriodType.Monthly)
			_slotPeriodType = timePeriodType;
		if (ViewModel != null) {
			_timePeriodType = timePeriodType;
			ViewModel.SetTimePeriodType(timePeriodType);
			BindToViewModel();
		}
	}

	public override bool CanSelect(int col, int row) {
		if (col < 0 || row < 0)
			return false;
		if (_resizing) {
			// check1 - cannot resize over another appointment
			// check2 - cannot resize into another column
			// check3 - resize region must be continuous
			// check4 - cannot resize negatively
			var check1 = false;
			var overlappingAppointment = ViewModel.GetAppointmentBlockAt(col, row);
			var appointment = ViewModel.GetAppointmentBlockAt(_resizingStart.Item1, _resizingStart.Item2);
			if (appointment == null)
				return false;
			if (overlappingAppointment == null)
				check1 = true;
			else
				check1 = appointment == overlappingAppointment;

			var check2 = _resizingEnd.Item1 == col;
			var check3 = Math.Abs(_resizingEnd.Item2 - row) == 1;
			var check4 = false;
			var appointmentStartRow = appointment.StartRow;
			var appointmentEndRow = appointment.EndRow;
			switch (_resizingBorder) {
				case ResizedAppointmentBorder.Top:
					check4 = row <= appointmentEndRow;
					break;
				case ResizedAppointmentBorder.Bottom:
					check4 = row >= appointmentStartRow;
					break;
			}

			return check1 && check2 && check3 && check4;
		}
		return base.CanSelect(col, row);
	}

	public override bool CanDragCell(int col, int row) {
		try {
			return ViewModel.GetAppointmentBlockAt(col, row) != null;
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
			return false;
		}
	}

	public override async void BeginDragging(int col, int row, Point mouseLocation) {
		try {
			// Select the appointment if not selected
			var appointment = ViewModel.GetAppointmentBlockAt(col, row);
			if (_selectedAppointment != appointment)
				SelectAppointment(appointment.AppointmentDataObject);

			// initiate dragging start
			if (!FireAppointmentDragStartingEvent(col, row))
				return;

			// Tell base grid the state is dragging
			SelectState = GridSelectingState.Dragging;

			if (appointment == null)
				throw new ArgumentOutOfRangeException("col, row", "No appointment found at specified position");

			int startCol = col, startRow = appointment.StartRow;
			int endCol = col, endRow = appointment.EndRow;

			TransformModelToGrid(ref startCol, ref startRow);
			TransformModelToGrid(ref endCol, ref endRow);
			var rectangle = _grid.RangeToRectangle(
new CellRange(
new Position(startRow, startCol), new Position(endRow, endCol)));

			var column = ViewModel.GetColumnAt(col);

			// The drag holds the appointment's picture and the cursors drawn from it, and releases them when it ends
			using var appointmentDragObject = new AppointmentDragObject {
				SourceColumn = Own(column, appointment),
				Appointment = appointment.AppointmentDataObject
			};

			using (var controlBitmap = new Bitmap(_grid.Width, _grid.Height)) {
				_grid.DrawToBitmap(controlBitmap, new Rectangle(0, 0, _grid.Width, _grid.Height));
				appointmentDragObject.AppointmentBitmap = controlBitmap.Copy(rectangle);
			}

			Debug.Assert(appointment != null);

			var startCellRectangle = _grid.PositionToRectangle(new Position(startRow, startCol));
			var offset = mouseLocation.Subtract(startCellRectangle.Location);
			Cursor.Position = Cursor.Position.Subtract(offset);
			appointmentDragObject.CursorOffset = offset;
			var result = base.DoDragDrop(appointmentDragObject, DragDropEffects.Move);
			if (result.HasAnyFlags(DragDropEffects.Move, DragDropEffects.Copy))
				FireAppointmentDraggedEvent(appointmentDragObject);

			Cursor.Position = Cursor.Position.Add(offset);
			EndDragging();

			FireMouseUp(0, 0, new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0));

			if (result.HasFlag(DragDropEffects.Copy))
				RefreshFromDataSource(); // if we dropped into another grid, then the source (this) needs to hydrate too
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	public virtual void DeselectAppointment() {
		var changed = _selectedAppointment != null;
		DeselectAppointmentInternal(true, true);
		if (changed)
			NotifyStateChanged();
	}

	public virtual void SelectAppointment(Appointment appointment) {
		var previous = SelectedAppointment;
		if (!ReferenceEquals(previous, appointment)) {
			SelectAppointmentInternal(appointment, true);
			if (!ReferenceEquals(previous, SelectedAppointment))
				NotifyStateChanged();
		}
	}

	// Appointment Selection
	public override void ClearSelection() => base.ClearSelection();

	/// <summary>Reads the data source and lays the period out on the calling thread. A refresh still running from
	/// <see cref="RefreshFromDataSourceAsync"/> is superseded.</summary>
	public virtual void RefreshFromDataSource() {
		_refreshGeneration++;
		ApplyViewModel(CreateViewModel(_dataSource, _view, TimePeriodStart, TimePeriodType, ColumnFilter));
	}

	/// <summary>Reads the data source and lays the period out on a worker, then shows the result on the UI thread. Use it when a data source
	/// computes many appointments, as <see cref="CalendarViewDataSource"/> does for recurring events. The calendar keeps showing what it shows
	/// until the new layout is ready; only the latest refresh is shown, so a refresh or period change made meanwhile wins. Call it on the UI
	/// thread. The data source's reads must allow another thread while the UI does not change the source.</summary>
	public virtual async Task RefreshFromDataSourceAsync(CancellationToken cancellationToken = default) {
		Guard.Ensure(!InvokeRequired, "Refresh the calendar from its UI thread.");
		var generation = ++_refreshGeneration;
		var (dataSource, view, start, period, filter) = (_dataSource, _view, TimePeriodStart, TimePeriodType, ColumnFilter);
		var viewModel = dataSource == null ? null : await Task.Run(() => CreateViewModel(dataSource, view, start, period, filter), cancellationToken);
		cancellationToken.ThrowIfCancellationRequested();
		if (generation == _refreshGeneration && !IsDisposed)
			ApplyViewModel(viewModel);
	}

	internal void FireAppointmentResizingStarted(int col, int row, ResizedAppointmentBorder borderType) {
		try {
			var cell = GetCell(col, row);
			_resizingStart = Tuple.Create(col, row);
			_resizingEnd = Tuple.Create(col, row);
			_resizing = true;
			//_resizingAppointment = ViewModel.GetAppointmentBlockAt(col, row);
			_resizingBorder = borderType;

			var appointment = ViewModel.GetAppointmentBlockAt(_resizingStart.Item1, _resizingStart.Item2);
			Debug.Assert(appointment != null);
			Debug.Assert(_resizingStart.Item1 == _resizingEnd.Item1);
			var column = ViewModel.GetColumnAt(_resizingStart.Item1);
			OnAppointmentResizingStart(column.ColumnDataObject, appointment.AppointmentDataObject);
			if (AppointmentResizingStarted != null)
				AppointmentResizingStarted(
					new AppointmentEvent {
						Source = this,
						SourceColumn = column.ColumnDataObject,
						Appointment = appointment.AppointmentDataObject
					}
				);
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	internal void FireAppointmentResizing(int col, int row) {
		try {

			#region Select grid cells

			_resizingEnd = Tuple.Create(col, row);
			_grid.Selection.ResetSelection(false);
			int startGridCol = _resizingStart.Item1, startGridRow = _resizingStart.Item2, endGridCol = _resizingEnd.Item1, endGridRow = _resizingEnd.Item2;
			TransformModelToGrid(ref startGridCol, ref startGridRow);
			TransformModelToGrid(ref endGridCol, ref endGridRow);
			_grid.Selection.SelectRange(new SourceGrid.CellRange(startGridRow, startGridCol, endGridRow, endGridCol), true);

			#endregion

			_resizingEnd = Tuple.Create(col, row);
			var appointment = ViewModel.GetAppointmentBlockAt(_resizingStart.Item1, _resizingStart.Item2);
			Debug.Assert(appointment != null);
			Debug.Assert(_resizingStart.Item1 == _resizingEnd.Item1);
			var column = ViewModel.GetColumnAt(_resizingStart.Item1);

			int minRow, maxRow;
			switch (_resizingBorder) {
				case ResizedAppointmentBorder.Top:
					minRow = _resizingEnd.Item2;
					maxRow = appointment.EndRow;
					break;
				case ResizedAppointmentBorder.Bottom:
					minRow = appointment.StartRow;
					maxRow = _resizingEnd.Item2;
					break;
				default:
					return;
			}

			var newStartTime = ViewModel.RowToStartTime(_resizingStart.Item1, minRow);
			var newEndTime = ViewModel.RowToEndTime(_resizingStart.Item1, maxRow);
			OnAppointmentResizing(Own(column, appointment), appointment.AppointmentDataObject, newStartTime, newEndTime);
			if (AppointmentResizing != null)
				AppointmentResizing(
					new AppointmentResizingEvent {
						Source = this,
						SourceColumn = Own(column, appointment),
						Appointment = appointment.AppointmentDataObject,
						SelectedStartTime = newStartTime,
						SelectedEndTime = newEndTime,
					}
				);
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	internal async Task FireAppointmentResizingFinishedAsync() {
		try {
			_resizing = false;
			var appointment = ViewModel.GetAppointmentBlockAt(_resizingStart.Item1, _resizingStart.Item2);
			Debug.Assert(appointment != null);
			Debug.Assert(_resizingStart.Item1 == _resizingEnd.Item1);
			var column = ViewModel.GetColumnAt(_resizingStart.Item1);
			int minRow, maxRow;
			switch (_resizingBorder) {
				case ResizedAppointmentBorder.Top:
					minRow = _resizingEnd.Item2;
					maxRow = appointment.EndRow;
					break;
				case ResizedAppointmentBorder.Bottom:
					minRow = appointment.StartRow;
					maxRow = _resizingEnd.Item2;
					break;
				default:
					return;
			}

			var newStartTime = ViewModel.RowToStartTime(_resizingStart.Item1, minRow);
			var newEndTime = ViewModel.RowToEndTime(_resizingStart.Item1, maxRow);
			string errorMessage;
			var resizeAccepted = OnAppointmentRescheduled(Own(column, appointment), appointment.AppointmentDataObject, newStartTime, newEndTime, out errorMessage);
			if (!resizeAccepted)
				await DialogEx.ShowAsync(this, SystemIconType.Error, "Scheduling Error", errorMessage ?? "Unable to reschedule appointment", "OK");
			else {
				if (AppointmentResizingFinished != null) {
					foreach (EventHandlerEx<AppointmentResizingFinishedEvent> handler in AppointmentResizingFinished.GetInvocationList()) {
						var eventArgs = new AppointmentResizingFinishedEvent {
							Source = this,
							SourceColumn = Own(column, appointment),
							Appointment = appointment.AppointmentDataObject,
							SelectedStartTime = newStartTime,
							SelectedEndTime = newEndTime,
						};
						handler.Invoke(eventArgs);
						resizeAccepted = !eventArgs.Cancel;
						if (!resizeAccepted) {
							await DialogEx.ShowAsync(this, SystemIconType.Error, "Scheduling Error", errorMessage ?? "Unable to reschedule appointment", "OK");
							ClearSelection();
							break;
						}
					}
				}
			}

			if (resizeAccepted)
				RescheduleAppointment(appointment.AppointmentDataObject, Own(column, appointment), Own(column, appointment), newStartTime, newEndTime);
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	internal bool FireAppointmentDragStartingEvent(int col, int row) {
		try {
			var column = ViewModel.GetColumnAt(col);
			if (column == null)
				return false;

			var appointment = ViewModel.GetAppointmentBlockAt(col, row);
			if (appointment == null)
				return false;

			var dragAccepted = OnAppointmentDragStarting(Own(column, appointment), appointment.AppointmentDataObject);
			if (dragAccepted) {
				if (AppointmentDragStarting != null) {
					foreach (EventHandlerEx<AppointmentDragStartingEvent> handler in AppointmentDragStarting.GetInvocationList()) {
						var eventArgs = new AppointmentDragStartingEvent {
							Source = this,
							SourceColumn = Own(column, appointment),
							Appointment = appointment.AppointmentDataObject
						};
						handler.Invoke(eventArgs);
						dragAccepted = !eventArgs.Cancel;
						if (!dragAccepted)
							break;
					}
				}
			}
			return dragAccepted;
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
			return false;
		}
	}

	internal void FireAppointmentDraggedEvent(AppointmentDragObject dragObject) {
		try {
			var sourceColumn = dragObject.SourceColumn;
			var appointment = dragObject.Appointment;
			if (appointment == null)
				throw new ArgumentException("dragObject", "Appointment property is null");

			OnAppointmentDrag(sourceColumn, appointment);
			if (AppointmentDragged != null)
				AppointmentDragged(
					new AppointmentDraggedEvent {
						Source = this,
						SourceColumn = sourceColumn,
						Appointment = appointment,
					}
				);
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	/// <summary>Asks whether the dragged appointment can be dropped on a cell, and leaves the answer and its words in the drag. One drag
	/// asks once for each cell it enters.</summary>
	internal bool FireAppointmentDraggingEvent(int col, int row, AppointmentDragObject dragObject) {
		if (dragObject.IsOver(this, col, row))
			return dragObject.Feedback.CanDrop;

		var feedback = AppointmentDropAssessment.Refuse();
		try {
			var dragOverColumn = ViewModel.GetColumnAt(col);
			if (dragOverColumn == null)
				return false;

			var sourceColumn = dragObject.SourceColumn;
			var appointment = dragObject.Appointment;
			if (appointment == null)
				throw new ArgumentException("dragObject", "Appointment property is null");

			var targetColumn = Target(dragOverColumn, sourceColumn);
			var draggingOverStartTime = base.HasColHeaders && row == -1 ? appointment.StartTime : ViewModel.RowToStartTime(col, row);
			var draggingOverEndTime = draggingOverStartTime.Add(appointment.EndTime.Subtract(appointment.StartTime));
			var assessment = OnAppointmentDragging(appointment, sourceColumn, targetColumn, draggingOverStartTime, draggingOverEndTime) ?? AppointmentDropAssessment.Accept();
			assessment = WithCalendarWords(assessment, appointment, sourceColumn, targetColumn, draggingOverStartTime, draggingOverEndTime);
			if (assessment.CanDrop && AppointmentDragging != null) {
				foreach (EventHandlerEx<AppointmentDraggingEvent> handler in AppointmentDragging.GetInvocationList()) {
					var eventArgs = new AppointmentDraggingEvent {
						Source = this,
						SourceColumn = sourceColumn,
						DestinationColumn = targetColumn,
						DestinationStartTime = draggingOverStartTime,
						DestinationEndTime = draggingOverEndTime,
						Appointment = appointment,
						Title = assessment.Title,
						Detail = assessment.Detail
					};
					handler.Invoke(eventArgs);
					if (!eventArgs.IsDestinationCompatible) {
						// Words the subscriber left as they were say what dropping would do, which is not a reason to refuse
						assessment = new AppointmentDropAssessment(
							false,
							eventArgs.Title == assessment.Title ? null : eventArgs.Title,
							eventArgs.Detail == assessment.Detail ? null : eventArgs.Detail
						);
					} else
						assessment = assessment with { Title = eventArgs.Title, Detail = eventArgs.Detail };
					assessment = WithCalendarWords(assessment, appointment, sourceColumn, targetColumn, draggingOverStartTime, draggingOverEndTime);
					if (!assessment.CanDrop)
						break;
				}
			}
			feedback = assessment;
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
			feedback = AppointmentDropAssessment.Refuse();
		} finally {
			dragObject.MoveOver(this, col, row, feedback);
		}
		return feedback.CanDrop;
	}

	internal bool FireAppointmentDropStartingEvent(AppointmentDragObject dragObject, int col, int row) {
		try {
			var column = ViewModel.GetColumnAt(col);
			if (column == null)
				return false;

			var sourceColumn = dragObject.SourceColumn;
			var appointment = dragObject.Appointment;
			if (appointment == null)
				return false;

			// The drop is decided by what the user was shown while dragging: a place framed in red takes no drop. A drop on a cell the
			// drag was never over is assessed here, as it lands.
			if (!FireAppointmentDraggingEvent(col, row, dragObject))
				return false;

			DateTime startTime, endTime;
			if (row < 0) {
				// appointment dragged over column header, which means use original start/end time
				startTime = appointment.StartTime;
				endTime = appointment.EndTime;
			} else {
				var rowStart = ViewModel.RowToStartTime(col, row);
				var offset = rowStart.Subtract(appointment.StartTime);
				startTime = appointment.StartTime.Add(offset);
				endTime = appointment.EndTime.Add(offset);
			}

			var dragAccepted = OnAppointmentDropStarting(sourceColumn, Target(column, sourceColumn), appointment, startTime, endTime);
			if (dragAccepted) {
				if (AppointmentDropStarting != null) {
					foreach (EventHandlerEx<AppointmentDropStartingEvent> handler in AppointmentDropStarting.GetInvocationList()) {
						var eventArgs =
							new AppointmentDropStartingEvent {
								Source = this,
								SourceColumn = sourceColumn,
								TargetColumn = Target(column, sourceColumn),
								StartTime = startTime,
								EndTime = endTime,
								Appointment = appointment
							};
						handler.Invoke(eventArgs);
						dragAccepted = !eventArgs.Cancel;
						if (!dragAccepted)
							break;
					}
				}
			}
			return dragAccepted;
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
			return false;
		}
	}

	internal void FireAppointmentDropEvent(AppointmentDragObject dragObject, int col, int row) {
		try {
			var column = ViewModel.GetColumnAt(col);
			if (column == null)
				throw new ArgumentOutOfRangeException("col");

			var sourceColumn = dragObject.SourceColumn;
			var appointment = dragObject.Appointment;
			if (appointment == null)
				throw new ArgumentException("dragObject", "Appointment property is null");

			DateTime startTime, endTime;
			if (row < 0) {
				// appointment dragged over column header, which means use original start/end time
				startTime = appointment.StartTime;
				endTime = appointment.EndTime;
			} else {
				var rowStart = ViewModel.RowToStartTime(col, row);
				var offset = rowStart.Subtract(appointment.StartTime);
				startTime = appointment.StartTime.Add(offset);
				endTime = appointment.EndTime.Add(offset);
			}

			OnAppointmentDrop(sourceColumn, Target(column, sourceColumn), appointment, startTime, endTime);
			if (AppointmentDrop != null)
				AppointmentDrop(
					new AppointmentDropEvent {
						Source = this,
						SourceColumn = sourceColumn,
						TargetColumn = Target(column, sourceColumn),
						StartTime = startTime,
						EndTime = endTime,
						Appointment = appointment
					}
				);
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	#region Binding

	protected override void BindToViewModel() {
		base.BindToViewModel();
		if (_selectedAppointment != null)
			SelectAppointmentInternal(_selectedAppointment.AppointmentDataObject, false);
	}

	protected override void BindCellWithCellDisplay(SourceGrid.Cells.Cell cell, CellViewModel cellDisplay, int col, int row) {
		base.BindCellWithCellDisplay(cell, cellDisplay, col, row);
		if (cellDisplay.Traits.HasFlag(CellTraits.Interior))
			cell.AddController(new FilledCellController(this));

		if (cellDisplay.Traits.HasFlag(CellTraits.Edge)) {
			if (CanResize) {
				if (cellDisplay.Traits.HasFlag(CellTraits.Top) && cellDisplay.Traits.HasFlag(CellTraits.Bottom))
					cell.AddController(new ResizableAppointmentCellController(this, true, true));
				else if (cellDisplay.Traits.HasFlag(CellTraits.Top))
					cell.AddController(new ResizableAppointmentCellController(this, true, false));
				else if (cellDisplay.Traits.HasFlag(CellTraits.Bottom))
					cell.AddController(new ResizableAppointmentCellController(this, false, true));
			} else
				cell.AddController(new FilledCellController(this));
		}
	}

	protected override void OnSelectingStarted(int col, int row) {
		if (_selectedAppointment != null)
			DeselectAppointment();
		base.OnSelectingStarted(col, row);
	}

	protected override void OnSelectingFinished(int startCol, int startRow, int endCol, int endRow) {
		base.OnSelectingFinished(startCol, startRow, endCol, endRow);
		if (startCol == endCol) {
			var appointmentColumn = ViewModel.GetColumnAt(startCol);
			var startTime = ViewModel.RowToStartTime(startCol, Math.Min(startRow, endRow));
			var endTime = ViewModel.RowToEndTime(startCol, Math.Max(startRow, endRow));
			FireFreeRegionSelected(appointmentColumn.ColumnDataObject, startTime, endTime);
		}
		ClearSelection();
	}

	#endregion

	#region Mouse

	protected override void OnCellClick(int col, int row) {
		base.OnCellClick(col, row);
		var appointment = ViewModel.GetAppointmentBlockAt(col, row);
		if (appointment != null)
			SelectAppointment(appointment.AppointmentDataObject);
	}

	protected override void OnCellDoubleClick(int col, int row) {
		var appointment = ViewModel.GetAppointmentBlockAt(col, row);
		if (appointment != null)
			FireAppointmentDoubleClick(Own(appointment.Column, appointment), appointment.AppointmentDataObject);
	}

	#endregion

	// Creating Appointments
	protected virtual void DeleteAppointment(AppointmentColumn column, Appointment appointment) {
		DataSource.DeleteAppointment(column, appointment);
		RefreshFromDataSource();
	}

	#region Event Triggers

	protected void FireAppointmentDoubleClick(AppointmentColumn column, Appointment appointment) {
		OnAppointmentDoubleClicked(column, appointment);
		if (AppointmentDoubleClicked != null)
			AppointmentDoubleClicked(
				new AppointmentEvent {
					Source = this,
					Appointment = appointment,
					SourceColumn = column
				}
			);
	}

	protected void OnAppointmentDoubleClicked(AppointmentColumn column, Appointment appointment) {
	}

	protected void FireFreeRegionSelected(AppointmentColumn column, DateTime startTime, DateTime endTime) {
		try {
			OnFreeRegionSelected(column, startTime, endTime);
			if (VisualCalendarFreeRegionSelected != null) {
				foreach (EventHandlerEx<VisualCalendarFreeRegionSelected> handler in VisualCalendarFreeRegionSelected.GetInvocationList()) {
					var eventArg = new VisualCalendarFreeRegionSelected {
						Source = this,
						Column = column,
						StartTime = startTime,
						EndTime = endTime
					};
					handler.Invoke(eventArg);
				}
			}
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	protected void OnFreeRegionSelected(AppointmentColumn column, DateTime startTime, DateTime endTime) {
	}

	private async void ResourceCalendar_DragGiveFeedback(object sender, GiveFeedbackEventArgs args) {
		try {
			// Over a calendar the cursor is the drag's own picture, which the calendar under the mouse sets
			args.UseDefaultCursors = args.Effect != DragDropEffects.Move;
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	private async void ResourceCalendar_DragDrop(object sender, DragEventArgs args) {
		try {
			if (!args.Data.GetDataPresent(typeof(AppointmentDragObject))) {
				args.Effect = DragDropEffects.None;
				return;
			}

			var appointmentDragObject = (AppointmentDragObject)args.Data.GetData(typeof(AppointmentDragObject));

			var screenPosition = new Point(args.X, args.Y);
			var gridPosition = _grid.PointToClient(screenPosition);
			var position = _grid.PositionAtPoint(gridPosition);
			var col = position.Column;
			var row = position.Row;
			TransformGridToModel(ref col, ref row);

			if (col < 0 || row < -1) {
				args.Effect = DragDropEffects.None;
				return;
			}

			if (!FireAppointmentDropStartingEvent(appointmentDragObject, col, row)) {
				args.Effect = DragDropEffects.None;
				return;
			}

			FireAppointmentDropEvent(appointmentDragObject, col, row);
			if (this.ViewModel.ContainsColumn(appointmentDragObject.SourceColumn))
				args.Effect = DragDropEffects.Move; // drag-n-drop occured within same visual calendar control
			else
				args.Effect = DragDropEffects.Copy; // drag-n-drop occured between two separate controls
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	private async void ResourceCalendar_DragOver(object sender, DragEventArgs args) {
		try {
			ProcessAppointmentDraggedOver(args);
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	private async void ResourceCalendar_DragLeave(object sender, EventArgs args) {
		try {
			// ...
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	private async void ResourceCalendar_DragEnter(object sender, DragEventArgs args) {
		try {
			ProcessAppointmentDraggedOver(args);
		} catch (Exception error) {
			await ExceptionDialog.ShowAsync(this, error);
		}
	}

	private void ProcessAppointmentDraggedOver(DragEventArgs args) {
		if (!args.Data.GetDataPresent(typeof(AppointmentDragObject))) {
			args.Effect = DragDropEffects.None;
			return;
		}
		var appointmentDragObject = args.Data.GetData(typeof(AppointmentDragObject)) as AppointmentDragObject;
		Debug.Assert(appointmentDragObject != null, "appointmentDragObject != null");

		var screenPosition = new Point(args.X, args.Y);
		var gridPosition = _grid.PointToClient(screenPosition);
		var position = _grid.PositionAtPoint(gridPosition);
		var col = position.Column;
		var row = position.Row;
		TransformGridToModel(ref col, ref row);

		if (col < 0 || row < -1) {
			args.Effect = DragDropEffects.None;
			return;
		}

		var columnViewModel = ViewModel.GetColumnAt(col);
		if (columnViewModel == null) {
			args.Effect = DragDropEffects.None;
			return;
		}

		// A place that refuses the appointment still shows the drag's picture, framed in red with the reason. The drop itself is refused
		// when it starts, by the same assessment.
		FireAppointmentDraggingEvent(col, row, appointmentDragObject);
		appointmentDragObject.ShowCursor(Font, LogicalToDeviceUnits(DragFrameThickness));
		args.Effect = DragDropEffects.Move;
	}

	#endregion

	#region Appointments Resizing

	protected virtual void OnAppointmentResizingStart(AppointmentColumn column, Appointment appointment) {
	}

	protected virtual void OnAppointmentResizing(AppointmentColumn column, Appointment appointment, DateTime newTime, DateTime endTime) {
	}

	protected virtual bool OnAppointmentRescheduled(AppointmentColumn column, Appointment appointment, DateTime newTime, DateTime endTime, out string errorMessage) {
		errorMessage = null;
		return true;
	}

	#endregion

	protected virtual bool OnAppointmentDragStarting(AppointmentColumn column, Appointment appointment) => true;

	protected virtual void OnAppointmentDrag(AppointmentColumn column, Appointment appointment) {
	}

	#region Appointment Drag-n-Drop

	/// <summary>Decides whether an appointment being dragged can be dropped on a column at a time, and what the bubble above it says. The
	/// calendar asks its data source, and writes the title and the detail the answer leaves out. This answer, with what the subscribers of
	/// <see cref="AppointmentDragging"/> make of it, also decides the drop: a refused place takes none.</summary>
	protected virtual AppointmentDropAssessment OnAppointmentDragging(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn overColumn, DateTime startTime, DateTime endTime)
		=> DataSource.AssessDrop(appointment, sourceColumn, overColumn, startTime, endTime);

	/// <summary>The calendar's last word on a drop that <see cref="OnAppointmentDragging"/> and the dragging subscribers accepted, before
	/// the subscribers of <see cref="AppointmentDropStarting"/> are asked. Whether the place can take the appointment is not decided here:
	/// that is the assessment the user was shown while dragging.</summary>
	protected virtual bool OnAppointmentDropStarting(AppointmentColumn originalColumn, AppointmentColumn targetColumn, Appointment appointment, DateTime startTime, DateTime endTime)
		=> startTime <= endTime;

	protected virtual void OnAppointmentDrop(AppointmentColumn originalColumn, AppointmentColumn targetColumn, Appointment appointment, DateTime startTime, DateTime endTime)
		=> RescheduleAppointment(appointment, originalColumn, targetColumn, startTime, endTime);

	protected virtual void RescheduleAppointment(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime newStartTime, DateTime newEndTime) {
		DataSource.Reschedule(appointment, sourceColumn, destColumn, newStartTime, newEndTime);
		RefreshFromDataSource();
		NotifyStateChanged();
	}

	/// <summary>The two-line caption above the time column, which names the week by its first and last days in the week view.</summary>
	protected override string GetPeriodCaption()
		=> _view == VisualCalendarView.Week && ViewModel != null ? $"{ViewModel.TimePeriodStart:d MMM} -{Environment.NewLine}{ViewModel.TimePeriodStart.AddDays(6):d MMM yyyy}" : base.GetPeriodCaption();

	// A week shares the width between its days, so all seven are in sight; a long text cannot widen one day at the others' cost.
	protected override (int Minimum, int Maximum) GetColumnWidthLimits(int columns) {
		var limits = base.GetColumnWidthLimits(columns);
		if (_view != VisualCalendarView.Week || columns == 0)
			return limits;
		var narrowestDay = LogicalToDeviceUnits(60);
		var share = Math.Max(narrowestDay, DataColumnsWidth / columns);
		return (Math.Min(limits.Minimum > 0 ? limits.Minimum : share, share), share);
	}

	// Fills the title and the detail an assessment leaves out with the calendar's own words
	private static AppointmentDropAssessment WithCalendarWords(AppointmentDropAssessment assessment, Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn targetColumn, DateTime startTime, DateTime endTime) {
		var unallocating = targetColumn is UnallocatedColumn;
		var otherDay = startTime.Date != appointment.StartTime.Date;
		var title = assessment.Title;
		if (string.IsNullOrWhiteSpace(title)) {
			var action = unallocating ? "Unallocate" : $"Reschedule {AppointmentDropAssessment.FormatPeriod(startTime, endTime, otherDay)}";
			title = assessment.CanDrop ? action : $"Cannot {action}";
		}
		var detail = assessment.Detail;
		if (string.IsNullOrWhiteSpace(detail)) {
			var subject = InOneLine(appointment.Subject, "the appointment");
			var source = InOneLine(sourceColumn?.Name, "its column");
			var target = InOneLine(targetColumn?.Name, "that column");
			if (!assessment.CanDrop)
				detail = unallocating ? $"{subject} cannot be unallocated." : $"{target} is not available at that time.";
			else if (unallocating)
				detail = sourceColumn is UnallocatedColumn ? $"{subject} stays where it is." : $"Removes {subject} from {source}.";
			else if (sourceColumn is UnallocatedColumn)
				detail = $"Allocates {subject} to {target}.";
			else if (!Equals(sourceColumn, targetColumn))
				detail = $"Moves {subject} from {source} to {target}.";
			else if (startTime == appointment.StartTime && endTime == appointment.EndTime)
				detail = $"{subject} stays where it is.";
			else
				detail = $"Moves {subject} from {AppointmentDropAssessment.FormatPeriod(appointment.StartTime, appointment.EndTime, otherDay)}.";
		}
		return assessment with { Title = title, Detail = detail };
	}

	// A subject or a column name may run over several lines in the calendar; in a sentence it is one line
	private static string InOneLine(string text, string whenEmpty) {
		if (string.IsNullOrWhiteSpace(text))
			return whenEmpty;
		return string.Join(" ", text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)).Truncate(60);
	}

	// A day column of the week view stands for no column of the data source; the appointment's own column does.
	private static AppointmentColumn Own(ColumnViewModel column, AppointmentViewModel appointment) => appointment?.SourceColumn ?? column.ColumnDataObject;

	// An appointment dropped on a day column stays in its own column; only its day and time change.
	private static AppointmentColumn Target(ColumnViewModel column, AppointmentColumn source) => column.ColumnDataObject is DayColumn ? source : column.ColumnDataObject;

	// Reads the data source into a view model. It touches no control, so it runs on a worker for the asynchronous refresh.
	private VisualCalendarViewModel CreateViewModel(IVisualCalendarDataSource dataSource, VisualCalendarView view, DateTime start, TimePeriodType period, VisualCalendarViewModelFilter filter)
		=> dataSource == null ? null
			: view == VisualCalendarView.Week ? ViewModelGenerator.ConvertWeek(dataSource, start, period, filter)
			: ViewModelGenerator.Convert(dataSource, start, period, filter);

	// Binds a view model to the grid and keeps the selected appointment selected when the new layout still shows it.
	private void ApplyViewModel(VisualCalendarViewModel viewModel) {
		using var update = EnterUpdateScope(FinishedUpdateBehaviour.DoNothing);
		ViewModel = viewModel;
		if (_selectedAppointment != null) {
			_selectedAppointment = ViewModel?.FindAppointmentByDataObject(_selectedAppointment.AppointmentDataObject);
			if (_selectedAppointment != null)
				SelectAppointmentInternal(_selectedAppointment.AppointmentDataObject, false);
		}
	}

	protected void SelectAppointmentInternal(Appointment appointment, bool fireEvent) {
		var appointmentViewModel = ViewModel.FindAppointmentByDataObject(appointment);
		if (appointmentViewModel != null) {
			if (_selectedAppointment != null)
				DeselectAppointmentInternal(true, fireEvent);

			_selectedAppointment = appointmentViewModel;
			var cellDisplays = appointmentViewModel.Lines;
			foreach (var cellDisplay in cellDisplays) {
				var cell = (SourceGrid.Cells.Cell)cellDisplay.GridCellObject;
				if (cell != null && cell.Column != null && cell.Row != null) {
					cell.View = new CellView(this, cellDisplay, true);
					RedrawCell(cell);
				}
			}
			if (fireEvent)
				FireAppointmentSelected(Own(appointmentViewModel.Column, appointmentViewModel), appointment);
		}
		// If appointmentViewModel is null it could mean that column is hidden, or is old. In either way, we defensively ignore.
	}

	protected void DeselectAppointmentInternal(bool redrawUI, bool fireEvent) {
		if (_selectedAppointment != null) {
			var selected = _selectedAppointment;
			_selectedAppointment = null;
			if (redrawUI) {
				foreach (var cellDisplay in selected.Lines) {
					var cell = (SourceGrid.Cells.Cell)cellDisplay.GridCellObject;
					if (cell != null && cell.Column != null && cell.Row != null) {
						cell.View = new CellView(this, cellDisplay, false);
						RedrawCell(cell);
					}
				}
			}
			if (fireEvent)
				FireAppointmentDeselectoed(Own(selected.Column, selected), selected.AppointmentDataObject);
		}
	}

	protected void FireAppointmentSelected(AppointmentColumn column, Appointment appointment) {
		try {
			OnAppointmentSelected(column, appointment);
			if (AppointmentSelected != null)
				AppointmentSelected(new AppointmentEvent { Source = this, SourceColumn = column, Appointment = appointment });
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	protected void OnAppointmentSelected(AppointmentColumn column, Appointment appointment) {
	}

	protected void FireAppointmentDeselectoed(AppointmentColumn column, Appointment appointment) {
		try {
			OnAppointmentDeselected(column, appointment);
			if (AppointmentDeselected != null)
				AppointmentDeselected(new AppointmentEvent { Source = this, SourceColumn = column, Appointment = appointment });
		} catch (Exception error) {
			_ = ExceptionDialog.ShowAsync(this, error);
		}
	}

	protected void OnAppointmentDeselected(AppointmentColumn column, Appointment appointment) {
	}

	#endregion
}
