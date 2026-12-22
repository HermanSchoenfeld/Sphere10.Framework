// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;
using System.Xml.Serialization;

namespace Sphere10.Framework.Web.VisualRenderer;
/// <summary>A table of text.</summary>
public sealed record Table : Block {

	/// <summary>Which cells are headers.</summary>
	[XmlAttribute("header"), DefaultValue(TableHeader.None)]
	public TableHeader Header { get; init; }

	/// <summary>The number of columns.</summary>
	[XmlAttribute("columnCount"), DefaultValue(0)]
	public int ColumnCount { get; init; }

	/// <summary>The width and colour the author gave each column, in the order of the columns. Missing columns are left to the table.</summary>
	[XmlArray("TableColumns"), XmlArrayItem("TableColumn")]
	public TableColumn[] Columns { get; init; } = [];

	/// <summary>The rows, from the top.</summary>
	[XmlElement("TableRow")]
	public TableRow[] Rows { get; init; } = [];

	/// <summary>Whether the first row is a header.</summary>
	[XmlIgnore]
	public bool FirstRowIsHeader => Header is TableHeader.Row or TableHeader.Both;

	/// <summary>Whether the first column is a header.</summary>
	[XmlIgnore]
	public bool FirstColumnIsHeader => Header is TableHeader.Column or TableHeader.Both;

	public bool ShouldSerializeColumns() => Columns is { Length: > 0 };
}