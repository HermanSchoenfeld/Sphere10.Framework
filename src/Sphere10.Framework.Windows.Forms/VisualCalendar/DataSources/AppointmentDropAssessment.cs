// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

/// <summary>What a calendar tells the user while an appointment is dragged over a column and time: whether it can be dropped there, and
/// the words of the bubble above the dragged appointment.</summary>
/// <param name="CanDrop">Whether the appointment can be dropped.</param>
/// <param name="Title">The bubble's first line, or null for the calendar's own: "Reschedule" with the new times, or "Cannot Reschedule".</param>
/// <param name="Detail">What dropping does, or why the appointment cannot be dropped. Null for the calendar's own words.</param>
public sealed record AppointmentDropAssessment(bool CanDrop, string Title, string Detail) {

	/// <summary>The appointment can be dropped, and <paramref name="detail"/> says what dropping does.</summary>
	public static AppointmentDropAssessment Accept(string detail = null) => new(true, null, detail);

	/// <summary>The appointment cannot be dropped, and <paramref name="reason"/> says why.</summary>
	public static AppointmentDropAssessment Refuse(string reason = null) => new(false, null, reason);

	/// <summary>A start and an end as a calendar writes them in its bubble: the times of day, each with its day when
	/// <paramref name="withDay"/> is set or the two fall on different days.</summary>
	public static string FormatPeriod(DateTime start, DateTime end, bool withDay = false) {
		var culture = CultureInfo.CurrentCulture;
		// An end at midnight belongs to the day it closes
		var sameDay = start.Date == end.Date || end == start.Date.AddDays(1);
		if (!sameDay)
			return $"{start.ToString("ddd d MMM HH:mm", culture)} – {end.ToString("ddd d MMM HH:mm", culture)}";
		var times = $"{start.ToString("HH:mm", culture)} – {end.ToString("HH:mm", culture)}";
		return withDay ? $"{start.ToString("ddd d MMM", culture)} {times}" : times;
	}
}
