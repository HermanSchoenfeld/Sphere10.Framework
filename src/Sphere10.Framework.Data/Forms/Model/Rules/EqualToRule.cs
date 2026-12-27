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

/// <summary>Requires a value to equal another field's, such as a repeated password: <c>&lt;EqualTo field="Password" /&gt;</c>. It applies to an empty value too.</summary>
public sealed record EqualToRule : Rule {

	/// <summary>The identifier of the field whose value this one has to equal.</summary>
	[XmlAttribute("field")]
	[JsonProperty("field", NullValueHandling = NullValueHandling.Ignore)]
	public string Field { get; init; }
}