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
/// <summary>A place, with its address and where it is on a map.</summary>
public sealed record PlaceValue : VisualValue {

	/// <summary>The place's name.</summary>
	[XmlAttribute("name"), DefaultValue("")]
	public string Name { get; init; } = "";

	/// <summary>The place's address.</summary>
	[XmlAttribute("address"), DefaultValue("")]
	public string Address { get; init; } = "";

	/// <summary>The latitude. <see cref="double.NaN"/> when unknown.</summary>
	[XmlAttribute("latitude")]
	public double Latitude { get; init; } = double.NaN;

	/// <summary>The longitude. <see cref="double.NaN"/> when unknown.</summary>
	[XmlAttribute("longitude")]
	public double Longitude { get; init; } = double.NaN;

	/// <summary>Whether the place has a position on a map.</summary>
	[XmlIgnore]
	public bool HasPosition => !double.IsNaN(Latitude) && !double.IsNaN(Longitude);

	public bool ShouldSerializeLatitude() => !double.IsNaN(Latitude);

	public bool ShouldSerializeLongitude() => !double.IsNaN(Longitude);
}