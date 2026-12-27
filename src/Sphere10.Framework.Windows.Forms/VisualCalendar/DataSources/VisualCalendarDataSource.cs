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

public class VisualCalendarDataSource : IVisualCalendarDataSource {
	private readonly IDictionary<AppointmentColumn, List<Appointment>> _visualCalendar;
	private readonly IList<Appointment> _unallocatedAppointments;

	public VisualCalendarDataSource() {
		_visualCalendar = new Dictionary<AppointmentColumn, List<Appointment>>();
		_unallocatedAppointments = new List<Appointment>();
		StartTime = DateTime.Now.ToMidnight();
		EndTime = StartTime.ToEndOfDay();
	}

	public virtual AppointmentColumn NewColumn(string name, object userObject) {
		var column = new AppointmentColumn {
			Name = name,
			UserObject = userObject
		};
		_visualCalendar.Add(column, new List<Appointment>());
		return column;
	}

	#region IVisualCalendarDataSource

	public DateTime StartTime { get; private set; }

	public DateTime EndTime { get; private set; }

	public void SetTimeRange(DateTime startTime, DateTime endTime) {
		StartTime = startTime;
		EndTime = endTime;
	}

	public virtual void Reschedule(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime newStartTime, DateTime newEndTime) {
		if (appointment == null)
			throw new ArgumentNullException(nameof(appointment));
		if (sourceColumn == null)
			throw new ArgumentNullException(nameof(sourceColumn));
		if (destColumn == null)
			throw new ArgumentNullException(nameof(destColumn));

		var sourceColumnIsUnallocated = sourceColumn is UnallocatedColumn;
		var destColumnIsUnallocated = destColumn is UnallocatedColumn;

		// Moved columns:
		//	Column to Column
		//	Column to UnallocatedColumn
		//	UnallocatedColumn to Column

		if (sourceColumnIsUnallocated && destColumnIsUnallocated) {
			throw new NotSupportedException("Dragging/resizing an appointment from an unallocated calendar to an unallocated calendar is not supported");
		} else if (!sourceColumnIsUnallocated && !destColumnIsUnallocated) {
			if (sourceColumn != destColumn) {
				// Column to Column
				CheckColumnExists(sourceColumn);
				CheckColumnExists(destColumn);
				_visualCalendar[sourceColumn].Remove(appointment);
				_visualCalendar[destColumn].Add(appointment);
			}
		} else if (!sourceColumnIsUnallocated) {
			//	Column to UnallocatedColumn
			CheckColumnExists(sourceColumn);
			_visualCalendar[sourceColumn].Remove(appointment);
			_unallocatedAppointments.Add(appointment);
		} else {
			//	UnallocatedColumn to Column
			CheckColumnExists(destColumn);
			_unallocatedAppointments.Remove(appointment);
			_visualCalendar[destColumn].Add(appointment);
		}

		appointment.StartTime = newStartTime;
		appointment.EndTime = newEndTime;

	}

	public Appointment NewAppointment(AppointmentColumn column, string id, DateTime startTime, DateTime endTime, string subject, string locationPart1, string locationPart2, string notes, Color color, object userObject) {
		if (column == null)
			throw new ArgumentNullException(nameof(column));

		var appointment = new Appointment {
			ID = id,
			StartTime = startTime,
			EndTime = endTime,
			Subject = subject,
			LocationPart1 = locationPart1,
			LocationPart2 = locationPart2,
			Notes = notes,
			Color = color,
			UserObject = userObject
		};
		if (column is UnallocatedColumn) {
			_unallocatedAppointments.Add(appointment);
		} else {
			CheckColumnExists(column);
			_visualCalendar[column].Add(appointment);
		}
		return appointment;
	}

	public virtual void DeleteAppointment(AppointmentColumn column, Appointment appointment) {
		if (column == null)
			throw new ArgumentNullException(nameof(column));

		if (column is UnallocatedColumn) {
			_unallocatedAppointments.Remove(appointment);
		} else {
			CheckColumnExists(column);
			_visualCalendar[column].Remove(appointment);
		}
	}

	public virtual IEnumerable<AppointmentColumn> GetColumns() {
		return _visualCalendar.Keys;
	}

	public IEnumerable<Appointment> GetAppointments(AppointmentColumn column) {
		if (column == null)
			throw new ArgumentNullException(nameof(column));

		if (column is UnallocatedColumn) {
			return _unallocatedAppointments;
		} else {
			CheckColumnExists(column);
			return _visualCalendar[column];
		}
	}

	public bool IsTimeAvailable(AppointmentColumn column, Appointment appointment, DateTime startTime, DateTime endTime) {
		if (column == null)
			throw new ArgumentNullException(nameof(column));

		CheckColumnExists(column);
		var overlappingAppointments =
			_visualCalendar[column]
				.Where(a => startTime < a.EndTime && endTime > a.StartTime)
				.Except(appointment);

		return !overlappingAppointments.Any();
	}

	/// <summary>Refuses a time another appointment of the column holds, and names that appointment.</summary>
	public virtual AppointmentDropAssessment AssessDrop(Appointment appointment, AppointmentColumn sourceColumn, AppointmentColumn destColumn, DateTime startTime, DateTime endTime) {
		if (destColumn == null)
			throw new ArgumentNullException(nameof(destColumn));

		// Unallocated appointments do not reserve a column
		if (destColumn is UnallocatedColumn)
			return AppointmentDropAssessment.Accept();

		CheckColumnExists(destColumn);
		var holder =
			_visualCalendar[destColumn]
				.Where(a => startTime < a.EndTime && endTime > a.StartTime)
				.Except(appointment)
				.OrderBy(a => a.StartTime)
				.FirstOrDefault();

		return holder == null
			? AppointmentDropAssessment.Accept()
			: AppointmentDropAssessment.Refuse($"{destColumn.Name} has {holder.Subject} from {AppointmentDropAssessment.FormatPeriod(holder.StartTime, holder.EndTime)}.");
	}

	public bool IsColumnCompatible(AppointmentColumn column, Appointment appointment) {
		return true;
	}

	#endregion


	#region Auxillary

	void CheckColumnExists(AppointmentColumn column) {
		if (!_visualCalendar.ContainsKey(column))
			throw new SoftwareException("Column '{0}' does not exist", column.Name);
	}

	#endregion

}

