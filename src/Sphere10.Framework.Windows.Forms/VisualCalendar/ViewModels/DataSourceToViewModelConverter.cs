// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

public class DataSourceToViewModelConverter {

	public virtual VisualCalendarViewModel Convert(IVisualCalendarDataSource dataSource, DateTime timePeriodStart, TimePeriodType timeView, VisualCalendarViewModelFilter columnFilter) {
		return new VisualCalendarViewModel(
			ConvertColumns(dataSource),
			timePeriodStart,
			timeView,
			columnFilter
		);
	}

	/// <summary>Lays one week out with a column for each day. The appointments of every data source column share their day's column;
	/// those that overlap go to further columns of that day, each filled from the left.</summary>
	public virtual VisualCalendarViewModel ConvertWeek(IVisualCalendarDataSource dataSource, DateTime weekStart, TimePeriodType timeView, VisualCalendarViewModelFilter columnFilter) {
		var all = dataSource.GetColumns().SelectMany(column => dataSource.GetAppointments(column).Select(appointment => (Column: column, Appointment: appointment))).ToArray();
		var columns = new List<ColumnViewModel>();
		for (var day = weekStart.Date; day < weekStart.Date.AddDays(7); day = day.AddDays(1)) {
			var nextDay = day.AddDays(1);
			var lanes = new List<List<AppointmentViewModel>> { new() };
			foreach (var item in all.Where(item => item.Appointment.StartTime < nextDay && (item.Appointment.EndTime > day || item.Appointment.StartTime >= day))
				.OrderBy(item => item.Appointment.StartTime).ThenBy(item => item.Appointment.Subject, StringComparer.CurrentCultureIgnoreCase)) {
				var lane = lanes.FirstOrDefault(candidate => candidate.Count == 0 || candidate[^1].AppointmentDataObject.EndTime <= item.Appointment.StartTime);
				if (lane == null)
					lanes.Add(lane = new List<AppointmentViewModel>());
				var viewModel = Convert(item.Appointment);
				viewModel.SourceColumn = item.Column;
				lane.Add(viewModel);
			}
			// Only a day's first column carries its name, so the further ones read as part of the same day.
			for (var index = 0; index < lanes.Count; index++)
				columns.Add(new ColumnViewModel(index == 0 ? day.ToString("ddd d MMM") : string.Empty, lanes[index].ToArray(), new DayColumn { Name = day.ToString("ddd d MMM"), Date = day }));
		}
		return new VisualCalendarViewModel(columns, weekStart.Date, timeView, columnFilter);
	}

	protected virtual IEnumerable<ColumnViewModel> ConvertColumns(IVisualCalendarDataSource dataSource) {
		var appointmentColumnViewModels = new List<ColumnViewModel>();
		foreach (var column in dataSource.GetColumns()) {
			var appointmentViewModels = new List<AppointmentViewModel>();
			foreach (var appointment in dataSource.GetAppointments(column)) {
				appointmentViewModels.Add(Convert(appointment));
			}
			var columnViewModel = Convert(column, appointmentViewModels);
			appointmentColumnViewModels.Add(columnViewModel);
		}
		return appointmentColumnViewModels;
	}


	protected virtual ColumnViewModel Convert(AppointmentColumn column, IEnumerable<AppointmentViewModel> appointmentViewModels)
		=> new ColumnViewModel(column.Name, appointmentViewModels.ToArray(), column);

	protected virtual AppointmentViewModel Convert(Appointment appointment) {
		return new AppointmentViewModel(
			appointment,
			RenderAppointmentCellsInternal
		);
	}

	private void RenderAppointmentCellsInternal(AppointmentViewModel viewModel, CellViewModel[] cells) {
		switch (cells.Length) {
			case 0:
				return;
			case 1:
			case 2:
			case 3:
				RenderAppointmentCellsTiny(viewModel, cells);
				break;
			case 4:
			case 5:
			case 6:
				RenderAppointmentCellsSmall(viewModel, cells);
				break;
			default:
				RenderTinyAppointmentCellsFull(viewModel, cells);
				break;
		}
	}

	protected virtual void RenderAppointmentCellsTiny(AppointmentViewModel viewModel, CellViewModel[] cells) {
		if (cells.Length < 1)
			throw new ArgumentOutOfRangeException("cells", "Must contain at least 1 cell(s)");

		var subjectString = (viewModel.AppointmentDataObject.Subject ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var location1 = (viewModel.AppointmentDataObject.LocationPart1 ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var location2 = (viewModel.AppointmentDataObject.LocationPart2 ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var notesString = (viewModel.AppointmentDataObject.Notes ?? string.Empty).Replace(Environment.NewLine, string.Empty);

		// The same order as the taller layouts, cut to the rows the block has: a block of two or three rows shows its location
		// or notes under the subject.
		var stringStack = new List<string>();
		foreach (var text in new[] { subjectString, location1, location2, notesString })
			if (!string.IsNullOrEmpty(text))
				stringStack.Add(text);

		for (var i = 0; i < stringStack.Count && i < cells.Length; i++)
			cells[i].Text = stringStack[i];
		if (!string.IsNullOrEmpty(subjectString))
			cells[0].FontStyle = FontStyle.Bold;

		ColorCells(cells, viewModel.Color);
	}

	protected virtual void RenderAppointmentCellsSmall(AppointmentViewModel viewModel, CellViewModel[] cells) {
		if (cells.Length < 4)
			throw new ArgumentOutOfRangeException("cells", "Must contain at least 4 cell(s)");

		var subjectString = (viewModel.AppointmentDataObject.Subject ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var location1 = (viewModel.AppointmentDataObject.LocationPart1 ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var location2 = (viewModel.AppointmentDataObject.LocationPart2 ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var notesString = (viewModel.AppointmentDataObject.Notes ?? string.Empty).Replace(Environment.NewLine, string.Empty);

		var stringStack = new List<string>();
		bool bold = false;

		if (!string.IsNullOrEmpty(subjectString)) {
			stringStack.Add(subjectString);
			bold = true;
		}

		if (!string.IsNullOrEmpty(location1)) {
			stringStack.Add(location1);
		}

		if (!string.IsNullOrEmpty(location2)) {
			stringStack.Add(location2);
		}

		if (!string.IsNullOrEmpty(notesString)) {
			stringStack.Add(notesString);
		}

		for (int i = 0; i < stringStack.Count; i++) {
			cells[i].Text = stringStack[i];
			if (i == 0 && bold)
				cells[i].FontStyle = FontStyle.Bold;
		}
		ColorCells(cells, viewModel.Color);
	}

	protected virtual void RenderTinyAppointmentCellsFull(AppointmentViewModel viewModel, CellViewModel[] cells) {
		if (cells.Length < 7)
			throw new ArgumentOutOfRangeException("cells", "Must contain at least 7 cell(s)");

		var subjectString = (viewModel.AppointmentDataObject.Subject ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var location1 = (viewModel.AppointmentDataObject.LocationPart1 ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var location2 = (viewModel.AppointmentDataObject.LocationPart2 ?? string.Empty).Replace(Environment.NewLine, string.Empty);
		var notesString = (viewModel.AppointmentDataObject.Notes ?? string.Empty).Replace(Environment.NewLine, string.Empty);

		// Like the shorter layouts, the subject leads; notes sit apart from the location below a blank line.
		var stringStack = new List<string>();
		bool bold = false;

		if (!string.IsNullOrEmpty(subjectString)) {
			stringStack.Add(subjectString);
			bold = true;
		}

		if (!string.IsNullOrEmpty(location1)) {
			stringStack.Add(location1);
		}

		if (!string.IsNullOrEmpty(location2)) {
			stringStack.Add(location2);
		}

		if (!string.IsNullOrEmpty(notesString)) {
			stringStack.Add(string.Empty);
			stringStack.Add(notesString);
		}

		for (int i = 0; i < stringStack.Count; i++) {
			cells[i].Text = stringStack[i];
		}

		if (bold)
			cells[0].FontStyle = FontStyle.Bold;
		ColorCells(cells, viewModel.Color);
	}

	private void ColorCells(CellViewModel[] cells, Color color) {
		foreach (var cell in cells) {
			cell.BackColor = color;
		}
	}
}

