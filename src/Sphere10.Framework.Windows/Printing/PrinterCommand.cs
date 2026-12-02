// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Printing;

/// <summary>What can be done to a printer.</summary>
public enum PrinterCommand {
	/// <summary>Pause the printer. Jobs wait until it is resumed.</summary>
	Pause,

	/// <summary>Resume the paused printer.</summary>
	Resume,

	/// <summary>Delete every print job of the printer.</summary>
	CancelAllJobs
}
