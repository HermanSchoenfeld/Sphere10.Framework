// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>Limits how many options of a check list may be chosen: <c>&lt;Count min="1" max="3" /&gt;</c>. It applies to an empty value too.</summary>
public sealed record CountRule : Rule {

	/// <summary>The fewest options that may be chosen. Zero, the default, sets no lower limit.</summary>
	[XmlAttribute("min"), DefaultValue(0)]
	[JsonProperty("min", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Min { get; init; }

	/// <summary>The most options that may be chosen. Zero, the default, sets no upper limit.</summary>
	[XmlAttribute("max"), DefaultValue(0)]
	[JsonProperty("max", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Max { get; init; }
}