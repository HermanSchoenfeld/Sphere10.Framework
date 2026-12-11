// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// A place on Earth: its name, its address and where it lies. A map view puts a marker at the coordinates, and every other
/// presentation shows the name and the address.
/// </summary>
public sealed record PlaceValue : VisualValue {

	/// <summary>The name of the place, or empty when it only has an address.</summary>
	public string Name { get; init; } = "";

	/// <summary>The postal address of the place, or empty when unknown.</summary>
	public string Address { get; init; } = "";

	/// <summary>The latitude of the place in degrees, positive to the north, or null when unknown.</summary>
	public double? Latitude { get; init; }

	/// <summary>The longitude of the place in degrees, positive to the east, or null when unknown.</summary>
	public double? Longitude { get; init; }
}
