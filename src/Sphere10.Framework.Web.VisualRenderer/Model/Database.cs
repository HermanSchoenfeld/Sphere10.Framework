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
/// <summary>A database: its properties, its records and the views that show them.</summary>
public sealed record Database : Block {

	/// <summary>The database's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The database's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>The properties, in order. Each record's values follow this order.</summary>
	[XmlArray("Properties"), XmlArrayItem("Property")]
	public Property[] Properties { get; init; } = [];

	public bool ShouldSerializeProperties() => Properties is { Length: > 0 };

	/// <summary>The records.</summary>
	[XmlElement("Record")]
	public Record[] Records { get; init; } = [];

	/// <summary>The views. A database without views is shown as a table.</summary>
	[XmlArray("Views"), XmlArrayItem("View")]
	public View[] Views { get; init; } = [];

	/// <summary>Other sets of properties and records that views of a dashboard show.</summary>
	[XmlArray("Sources"), XmlArrayItem("Source")]
	public DatabaseSource[] Sources { get; init; } = [];

	public bool ShouldSerializeViews() => Views is { Length: > 0 };

	public bool ShouldSerializeSources() => Sources is { Length: > 0 };
}