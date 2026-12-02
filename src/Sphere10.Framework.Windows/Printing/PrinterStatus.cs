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

/// <summary>What a printer reports about itself. Several can hold at once.</summary>
[Flags]
public enum PrinterStatus : uint {
	/// <summary>Ready.</summary>
	[Description("Ready")]
	None = 0,

	/// <summary>Paused.</summary>
	[Description("Paused")]
	Paused = 0x1,

	/// <summary>Error.</summary>
	[Description("Error")]
	Error = 0x2,

	/// <summary>Pending Deletion.</summary>
	[Description("Pending Deletion")]
	PendingDeletion = 0x4,

	/// <summary>Paper Jam.</summary>
	[Description("Paper Jam")]
	PaperJam = 0x8,

	/// <summary>Paper Out.</summary>
	[Description("Paper Out")]
	PaperOut = 0x10,

	/// <summary>Manual Feed.</summary>
	[Description("Manual Feed")]
	ManualFeed = 0x20,

	/// <summary>Paper Problem.</summary>
	[Description("Paper Problem")]
	PaperProblem = 0x40,

	/// <summary>Offline.</summary>
	[Description("Offline")]
	Offline = 0x80,

	/// <summary>Input / Output Active.</summary>
	[Description("Input / Output Active")]
	IoActive = 0x100,

	/// <summary>Busy.</summary>
	[Description("Busy")]
	Busy = 0x200,

	/// <summary>Printing.</summary>
	[Description("Printing")]
	Printing = 0x400,

	/// <summary>Output Bin Full.</summary>
	[Description("Output Bin Full")]
	OutputBinFull = 0x800,

	/// <summary>Not Available.</summary>
	[Description("Not Available")]
	NotAvailable = 0x1000,

	/// <summary>Waiting.</summary>
	[Description("Waiting")]
	Waiting = 0x2000,

	/// <summary>Processing.</summary>
	[Description("Processing")]
	Processing = 0x4000,

	/// <summary>Initializing.</summary>
	[Description("Initializing")]
	Initializing = 0x8000,

	/// <summary>Warming Up.</summary>
	[Description("Warming Up")]
	WarmingUp = 0x10000,

	/// <summary>Toner Low.</summary>
	[Description("Toner Low")]
	TonerLow = 0x20000,

	/// <summary>No Toner.</summary>
	[Description("No Toner")]
	NoToner = 0x40000,

	/// <summary>Page Not Printed.</summary>
	[Description("Page Not Printed")]
	PagePunt = 0x80000,

	/// <summary>User Intervention Required.</summary>
	[Description("User Intervention Required")]
	UserIntervention = 0x100000,

	/// <summary>Out Of Memory.</summary>
	[Description("Out Of Memory")]
	OutOfMemory = 0x200000,

	/// <summary>Door Open.</summary>
	[Description("Door Open")]
	DoorOpen = 0x400000,

	/// <summary>Server Unknown.</summary>
	[Description("Server Unknown")]
	ServerUnknown = 0x800000,

	/// <summary>Power Save.</summary>
	[Description("Power Save")]
	PowerSave = 0x1000000
}
