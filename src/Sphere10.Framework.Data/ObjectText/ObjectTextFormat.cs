// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;

namespace Sphere10.Framework.Data;

/// <summary>The text forms <see cref="ObjectTextFormatter"/> writes an object graph in.</summary>
/// <remarks>The descriptions are the captions a user sees, through <c>Tools.Enums.GetDisplayText</c>.</remarks>
public enum ObjectTextFormat {
	/// <summary>A plain-text report: headings underlined, tables as tab-separated lines.</summary>
	Text,

	/// <summary>One line of <c>Caption: value</c> pairs separated by commas, with a nested object in braces and a list in brackets.</summary>
	[Description("Flat Single Line")]
	FlatSingleLine,

	/// <summary>A Markdown report: headings and pipe tables with every cell escaped as literal text.</summary>
	Markdown,

	/// <summary>Indented JSON written by the formatter's serializer options.</summary>
	[Description("JSON")]
	Json,

	/// <summary>Indented XML with one element per member and an <c>Item</c> element per list entry.</summary>
	[Description("XML")]
	Xml,

	/// <summary>Comma-separated rows, one per list entry or one for a single object, safe to open in a spreadsheet.</summary>
	[Description("CSV")]
	Csv
}
