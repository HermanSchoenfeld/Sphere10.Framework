// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

public sealed record DatabaseColumn {
	public string Key { get; init; } = "";

	public string Label { get; init; } = "";

	public string Type { get; init; } = "text";

	/// <summary>
	/// Whether the column holds the title of each row. A card and a list line already show the title of their row, so they leave this
	/// column out of the row's other values.
	/// </summary>
	public bool IsTitle { get; init; }
}
