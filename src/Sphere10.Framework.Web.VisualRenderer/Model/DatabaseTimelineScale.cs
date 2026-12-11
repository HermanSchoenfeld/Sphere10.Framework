// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>How much time a timeline shows at once.</summary>
public enum DatabaseTimelineScale {

	/// <summary>Hours of a day.</summary>
	Hours,

	/// <summary>Single days.</summary>
	Day,

	/// <summary>A week.</summary>
	Week,

	/// <summary>Two weeks.</summary>
	BiWeek,

	/// <summary>A month.</summary>
	Month,

	/// <summary>A quarter of a year.</summary>
	Quarter,

	/// <summary>A year.</summary>
	Year,

	/// <summary>Several years.</summary>
	Years
}
