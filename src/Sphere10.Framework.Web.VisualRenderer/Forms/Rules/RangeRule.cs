// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>Limits a value to a range, compared as its field compares values: numbers, dates or times. <c>&lt;Range min="1" max="10" /&gt;</c>.</summary>
public sealed record RangeRule : Rule {

	/// <summary>The lowest value allowed, written as the field writes its values, or null for no lower limit.</summary>
	[XmlAttribute("min")]
	[JsonProperty("min", NullValueHandling = NullValueHandling.Ignore)]
	public string Min { get; init; }

	/// <summary>The highest value allowed, written as the field writes its values, or null for no upper limit.</summary>
	[XmlAttribute("max")]
	[JsonProperty("max", NullValueHandling = NullValueHandling.Ignore)]
	public string Max { get; init; }
}