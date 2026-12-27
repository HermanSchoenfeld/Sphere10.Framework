// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Drawing;
using System.Windows.Forms;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

/// <summary>One drag of an appointment, from the mouse going down on it to the drop: what is dragged, the cell it is over, what the
/// calendar under it says about dropping there, and the picture that says so.</summary>
internal sealed class AppointmentDragObject : IDisposable {
	private VisualCalendar _over;
	private int _overColumn;
	private int _overRow;
	private AppointmentDragImage _image;
	private AppointmentDropAssessment _shown;

	public AppointmentColumn SourceColumn { get; set; }

	public Appointment Appointment { get; set; }

	/// <summary>The appointment as its calendar shows it. This object owns it.</summary>
	public Bitmap AppointmentBitmap { get; set; }

	public Point CursorOffset { get; set; }

	/// <summary>What the calendar the appointment is over says about dropping it on the cell it is over, or null before it is over one.</summary>
	public AppointmentDropAssessment Feedback { get; private set; }

	/// <summary>Whether <see cref="Feedback"/> already answers for this cell of this calendar. The mouse moves many times within one cell.</summary>
	internal bool IsOver(VisualCalendar calendar, int column, int row)
		=> Feedback != null && ReferenceEquals(_over, calendar) && _overColumn == column && _overRow == row;

	internal void MoveOver(VisualCalendar calendar, int column, int row, AppointmentDropAssessment feedback) {
		_over = calendar;
		_overColumn = column;
		_overRow = row;
		Feedback = feedback;
	}

	/// <summary>Makes the picture of <see cref="Feedback"/> the mouse cursor. The picture is drawn again only when the feedback changes.</summary>
	internal void ShowCursor(Font font, int borderThickness) {
		if (AppointmentBitmap == null || Feedback == null)
			return;
		var previous = _image;
		if (previous == null || !Equals(_shown, Feedback)) {
			_image = AppointmentDragImage.Create(AppointmentBitmap, Feedback, font, borderThickness);
			_shown = Feedback;
		}
		Cursor.Current = _image.Cursor;

		// Released only now, when it is no longer the cursor on screen
		if (!ReferenceEquals(previous, _image))
			previous?.Dispose();
	}

	public void Dispose() {
		_image?.Dispose();
		_image = null;
		AppointmentBitmap?.Dispose();
		AppointmentBitmap = null;
	}
}
