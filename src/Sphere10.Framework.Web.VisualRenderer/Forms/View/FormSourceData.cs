// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Where the page fetches the options of a choice field from. The address returns a JSON array of rows. A <c>{FieldID}</c> token in it
/// names a field whose value it takes, and the options are fetched again whenever one of those fields changes.
/// </summary>
public sealed record FormSourceData {
	/// <summary>The address of the rows, with its <c>{FieldID}</c> tokens still in it.</summary>
	public string Url { get; init; } = "";

	/// <summary>The member of a row that holds an option's value.</summary>
	public string ValueField { get; init; } = "value";

	/// <summary>The member of a row that holds an option's text.</summary>
	public string TextField { get; init; } = "text";

	/// <summary>The fields whose values the address takes, which the options depend on.</summary>
	public string[] DependsOn { get; init; } = Array.Empty<string>();
}
