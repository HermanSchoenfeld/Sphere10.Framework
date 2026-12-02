// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Windows.Printing;

/// <summary>What can be done to a print job.</summary>
public enum PrintJobCommand {
	/// <summary>Pause the job.</summary>
	Pause,

	/// <summary>Resume the paused job.</summary>
	Resume,

	/// <summary>Print the job from its start again.</summary>
	Restart,

	/// <summary>Delete the job.</summary>
	Cancel
}
