// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;

namespace Sphere10.Framework.Windows.Printing;

/// <summary>The state of a print job. Several can hold at once.</summary>
[Flags]
public enum PrintJobStatus : uint {
	/// <summary>Waiting.</summary>
	[Description("Waiting")]
	None = 0,

	/// <summary>Paused.</summary>
	[Description("Paused")]
	Paused = 0x1,

	/// <summary>Error.</summary>
	[Description("Error")]
	Error = 0x2,

	/// <summary>Deleting.</summary>
	[Description("Deleting")]
	Deleting = 0x4,

	/// <summary>Spooling.</summary>
	[Description("Spooling")]
	Spooling = 0x8,

	/// <summary>Printing.</summary>
	[Description("Printing")]
	Printing = 0x10,

	/// <summary>Offline.</summary>
	[Description("Offline")]
	Offline = 0x20,

	/// <summary>Paper Out.</summary>
	[Description("Paper Out")]
	PaperOut = 0x40,

	/// <summary>Printed.</summary>
	[Description("Printed")]
	Printed = 0x80,

	/// <summary>Deleted.</summary>
	[Description("Deleted")]
	Deleted = 0x100,

	/// <summary>Blocked By Driver.</summary>
	[Description("Blocked By Driver")]
	BlockedDeviceQueue = 0x200,

	/// <summary>User Intervention Required.</summary>
	[Description("User Intervention Required")]
	UserIntervention = 0x400,

	/// <summary>Restarted.</summary>
	[Description("Restarted")]
	Restarted = 0x800,

	/// <summary>Complete.</summary>
	[Description("Complete")]
	Complete = 0x1000,

	/// <summary>Retained.</summary>
	[Description("Retained")]
	Retained = 0x2000,

	/// <summary>Rendering Locally.</summary>
	[Description("Rendering Locally")]
	RenderingLocally = 0x4000
}
