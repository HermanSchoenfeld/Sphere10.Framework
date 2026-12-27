// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>An option of a choice field or a row of a data source: the value stored, the text shown and, for a row, its other columns.</summary>
[JsonObject(MemberSerialization.OptIn)]
public sealed record Option {

	/// <summary>Creates an empty option.</summary>
	public Option() {
	}

	/// <summary>Creates an option.</summary>
	/// <param name="value">The value stored when the option is chosen.</param>
	/// <param name="text">The text shown.</param>
	public Option(string value, string text) {
		Value = value;
		Text = text;
	}

	/// <summary>The value stored when the option is chosen. An option written without one has its text as its value once bound.</summary>
	[XmlAttribute("value")]
	[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
	public string Value { get; init; }

	/// <summary>The text shown.</summary>
	[XmlText]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; init; }

	/// <summary>The other columns of a data source's row, which a repeater's template may name as tokens, or null.</summary>
	[XmlIgnore]
	[JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<string, string> Data { get; init; }
}
