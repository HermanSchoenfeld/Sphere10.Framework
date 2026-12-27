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

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

public interface IVisualCalendarDataSource {
	void SetTimeRange(DateTime startTime, DateTime endTime);

	void Reschedule(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime newStartTime, DateTime newEndTime);

	Appointment NewAppointment(AppointmentColumn column, string id, DateTime startTime, DateTime endTime, string subject, string locationPart1, string locationPart2, string notes, Color color, object userObject);

	void DeleteAppointment(AppointmentColumn column, Appointment appointment);

	IEnumerable<AppointmentColumn> GetColumns();

	IEnumerable<Appointment> GetAppointments(AppointmentColumn column);

	bool IsTimeAvailable(AppointmentColumn column, Appointment appointment, DateTime startTime, DateTime endTime);

	/// <summary>Says whether an appointment being dragged can be dropped on a column at a time, and in words what dropping does or why it
	/// is refused. The calendar shows the words above the dragged appointment, and writes its own where the source gives none. The
	/// answer also decides the drop itself: the calendar performs none on a place this refuses, and asks <see cref="IsTimeAvailable"/>
	/// only through this method. A source that does not implement this answers from <see cref="IsTimeAvailable"/>, without words.</summary>
	AppointmentDropAssessment AssessDrop(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime startTime, DateTime endTime)
		=> IsTimeAvailable(destColumn, appointment, startTime, endTime) ? AppointmentDropAssessment.Accept() : AppointmentDropAssessment.Refuse();
}

