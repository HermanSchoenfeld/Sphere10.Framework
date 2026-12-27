// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

[ToolboxItem(true)]
public class UnallocatedCalendar : VisualCalendar {

	public UnallocatedCalendar() : base(new DataSourceToUnallocatedViewModelConverter()) {
		HasRowHeaders = false;
		_grid.AutoStretchColumnsToFitWidth = true;
	}

	public override bool CanResize {
		get { return false; }
		set { base.CanResize = value; }
	}

	public new virtual UnallocatedCalendarViewModel ViewModel {
		get { return base.ViewModel as UnallocatedCalendarViewModel; }
		set {
			base.ViewModel = value as UnallocatedCalendarViewModel; // base will bind
		}
	}

	protected override void BindToViewModel() {
		base.BindToViewModel();
		if (ViewModel != null) {
			for (int i = 0; i < ViewModel.GetRowCount(); i++)
				base.RedrawCell(0, i);
		}
	}

	// The list takes every appointment, and keeps what the source says dropping does
	protected override AppointmentDropAssessment OnAppointmentDragging(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn overColumn, DateTime startTime, DateTime endTime) {
		var assessment = base.OnAppointmentDragging(appointment, sourceColumn, overColumn, startTime, endTime);
		return assessment is { CanDrop: true } ? assessment : AppointmentDropAssessment.Accept();
	}

	public override bool CanSelect(int col, int row) {
		return false;
	}

	public override bool CanDragCell(int col, int row) {
		return ViewModel.GetAppointmentBlockAt(col, row) != null;
	}

	protected override bool OnAppointmentDropStarting(AppointmentColumn originalColumn, AppointmentColumn targetColumn, Appointment appointment, DateTime startTime, DateTime endTime) {
		return true;
	}
}

