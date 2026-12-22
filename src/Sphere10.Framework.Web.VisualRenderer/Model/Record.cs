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
/// <summary>One record of a database, with its values in the order of the database's properties.</summary>
public sealed record Record : Node {

	/// <summary>Identifies the record to the views and groups that list it. Unique among the records of its database or source.</summary>
	[XmlAttribute("key"), DefaultValue("")]
	public string Key { get; init; } = "";

	/// <summary>The record's title.</summary>
	[XmlAttribute("title"), DefaultValue("")]
	public string Title { get; init; } = "";

	/// <summary>The address of the record's page, or null.</summary>
	[XmlAttribute("url")]
	public string Url { get; init; }

	/// <summary>The record's icon: an emoji or the address of a picture.</summary>
	[XmlAttribute("icon")]
	public string Icon { get; init; }

	/// <summary>The address of the record's cover, or null.</summary>
	[XmlAttribute("cover")]
	public string Cover { get; init; }

	/// <summary>The part of the cover kept in view on a card: 0 its top, 1 its bottom. <see cref="double.NaN"/> leaves it to the theme.</summary>
	[XmlAttribute("coverPosition")]
	public double CoverPosition { get; init; } = double.NaN;

	/// <summary>The address of the first picture in the record's page, or null.</summary>
	[XmlAttribute("contentImage")]
	public string ContentImage { get; init; }

	/// <summary>
	/// The values. Each names its property; values that name none follow the order of the properties. Their elements are the values
	/// of <see cref="VisualMarkup"/>.
	/// </summary>
	public VisualValue[] Values { get; init; } = [];

	/// <summary>Whether the cover has a position.</summary>
	[XmlIgnore]
	public bool HasCoverPosition => !double.IsNaN(CoverPosition);

	public bool ShouldSerializeCoverPosition() => HasCoverPosition;

	/// <summary>
	/// Returns the record's value of a property: the value that names it, or else the value at the property's place when that value
	/// names no property. A record without one has an <see cref="EmptyValue"/>.
	/// </summary>
	/// <param name="property">The property.</param>
	/// <param name="index">The property's place among its database's properties.</param>
	public VisualValue GetValue(Property property, int index) {
		foreach (var value in Values)
			if (value != null && value.Property != null && value.Property == property.Key)
				return value;
		return index < Values.Length && Values[index] is { Property: null } positional ? positional : new EmptyValue();
	}
}