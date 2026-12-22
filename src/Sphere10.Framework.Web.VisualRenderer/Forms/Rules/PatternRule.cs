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

/// <summary>
/// Requires a value to match a regular expression as a whole, read in the ECMAScript flavour as a browser's <c>pattern</c> attribute
/// reads it: <c>&lt;Pattern value="[A-Z]{3}" message="Three capital letters" /&gt;</c>. It needs a message of its own.
/// </summary>
public sealed record PatternRule : Rule {

	/// <summary>The regular expression, without anchors.</summary>
	[XmlAttribute("value")]
	[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
	public string Value { get; init; }
}