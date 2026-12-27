// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld <herman@sphere10.com>
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Data.Forms;

/// <summary>A cell of a <see cref="FormColumns"/> row, the element <c>&lt;Column&gt;</c>.</summary>
[XmlRoot("Column")]
public sealed record FormColumn : FormContainer {

	/// <summary>The weight of the cell in its row, or 0 for an equal share.</summary>
	[XmlAttribute("width"), DefaultValue(0d)]
	[JsonProperty("width", Order = -10, DefaultValueHandling = DefaultValueHandling.Ignore)]
	public double Width { get; init; }
}
