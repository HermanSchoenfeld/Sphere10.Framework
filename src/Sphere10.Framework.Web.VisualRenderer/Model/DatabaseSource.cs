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
/// <summary>A set of properties and records that views of a dashboard show beside the database's own.</summary>
public sealed record DatabaseSource {

	/// <summary>Identifies the source to the views that show it.</summary>
	[XmlAttribute("key"), DefaultValue("")]
	public string Key { get; init; } = "";

	/// <summary>The properties, in order.</summary>
	[XmlArray("Properties"), XmlArrayItem("Property")]
	public Property[] Properties { get; init; } = [];

	public bool ShouldSerializeProperties() => Properties is { Length: > 0 };

	/// <summary>The records.</summary>
	[XmlElement("Record")]
	public Record[] Records { get; init; } = [];
}