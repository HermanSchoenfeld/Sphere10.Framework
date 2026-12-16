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

namespace Sphere10.Framework.Application;

/// <summary>
/// One choice of a list, and one row of a form data source. A host source is an <c>IDataSource</c> of these, so every existing
/// data source and decorator can supply the rows.
/// </summary>
[JsonObject(MemberSerialization.OptIn)]
public class FormOption {

	/// <summary>Creates an empty option, for the serializers.</summary>
	public FormOption() {
	}

	/// <summary>Creates an option.</summary>
	/// <param name="value">The value stored when the option is chosen.</param>
	/// <param name="text">The text the visitor reads.</param>
	public FormOption(string value, string text) {
		Value = value;
		Text = text;
	}

	/// <summary>The value stored when the option is chosen. An option without one is a prompt, such as "Select an option".</summary>
	[XmlAttribute("value")]
	[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
	public string Value { get; set; }

	/// <summary>The text the visitor reads.</summary>
	[XmlText]
	[JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
	public string Text { get; set; }

	/// <summary>Further columns of a data source row by name, which a repeater's template may use as tokens. Null for none.</summary>
	[XmlIgnore]
	[JsonProperty("data", NullValueHandling = NullValueHandling.Ignore)]
	public Dictionary<string, string> Data { get; set; }
}
