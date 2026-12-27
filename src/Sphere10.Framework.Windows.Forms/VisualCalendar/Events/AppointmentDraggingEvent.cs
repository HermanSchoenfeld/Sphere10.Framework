// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms.VisualCalendar;

/// <summary>Raised as a dragged appointment moves over a column and time its data source accepts. A subscriber may refuse the place
/// by clearing <see cref="IsDestinationCompatible"/>, and may change the words of the bubble above the dragged appointment.</summary>
public class AppointmentDraggingEvent : AppointmentEvent {

	public AppointmentDraggingEvent() {
		DestinationColumn = null;
		IsDestinationCompatible = true;
	}

	public AppointmentColumn DestinationColumn { get; set; }
	public DateTime DestinationStartTime { get; set; }
	public DateTime DestinationEndTime { get; set; }
	public bool IsDestinationCompatible { get; set; }

	/// <summary>The bubble's first line, as the calendar would write it.</summary>
	public string Title { get; set; }

	/// <summary>What dropping here does, as the calendar would write it. A subscriber that refuses the place sets the reason here; the
	/// calendar writes its own reason when this is left as it was or cleared.</summary>
	public string Detail { get; set; }
}

