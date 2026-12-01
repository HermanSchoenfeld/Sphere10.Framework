// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.AspNetCore.Blazor;

/// <summary>A move of a grid's selected row asked for by a key or the mouse wheel.</summary>
public enum BlazorGridRowNavigation {
	/// <summary>The row above the selected one (the Up key, the wheel turned up). With no row selected, the last displayed row.</summary>
	Previous,

	/// <summary>The row below the selected one (the Down key, the wheel turned down). With no row selected, the first displayed row.</summary>
	Next,

	/// <summary>The previous page (Page Up). A grid without pages moves the selection up by the rows its viewport shows.</summary>
	PreviousPage,

	/// <summary>The next page (Page Down). A grid without pages moves the selection down by the rows its viewport shows.</summary>
	NextPage,

	/// <summary>The first row of the whole result (Home), turning to the first page.</summary>
	First,

	/// <summary>The last row of the whole result (End), turning to the last page.</summary>
	Last
}
