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

/// <summary>How a printer is set up. Windows has more bits than are named here.</summary>
[Flags]
public enum PrinterAttributes : uint {
	/// <summary>None of them.</summary>
	[Description("None")]
	None = 0,

	/// <summary>Queued.</summary>
	[Description("Queued")]
	Queued = 0x1,

	/// <summary>Direct.</summary>
	[Description("Direct")]
	Direct = 0x2,

	/// <summary>Default.</summary>
	[Description("Default")]
	Default = 0x4,

	/// <summary>Shared.</summary>
	[Description("Shared")]
	Shared = 0x8,

	/// <summary>Network.</summary>
	[Description("Network")]
	Network = 0x10,

	/// <summary>Hidden.</summary>
	[Description("Hidden")]
	Hidden = 0x20,

	/// <summary>Local.</summary>
	[Description("Local")]
	Local = 0x40,

	/// <summary>Keep Printed Jobs.</summary>
	[Description("Keep Printed Jobs")]
	KeepPrintedJobs = 0x100,

	/// <summary>Work Offline.</summary>
	[Description("Work Offline")]
	WorkOffline = 0x400,

	/// <summary>Published.</summary>
	[Description("Published")]
	Published = 0x2000,

	/// <summary>Fax.</summary>
	[Description("Fax")]
	Fax = 0x4000
}
