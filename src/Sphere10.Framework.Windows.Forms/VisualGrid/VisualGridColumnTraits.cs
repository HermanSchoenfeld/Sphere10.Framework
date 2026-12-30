// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Windows.Forms;

/// <summary>How a grid column presents its cells, beyond what its display type sets. A column declares none by default.</summary>
[Flags]
public enum VisualGridColumnTraits {
	None = 0,

	/// <summary>The column's cell text ends at the right edge of the cell, as amounts and counts usually do. The header stays at the left.</summary>
	RightAligned = 1 << 0
}
