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

/// <summary>A rule the host checks with the evaluator it registered under the rule's name: <c>&lt;Custom name="company-email" /&gt;</c>.</summary>
public sealed record CustomRule : Rule {

	/// <summary>The name the host's evaluator is registered under.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; init; }

	/// <summary>A value the evaluator reads, such as a list of domains, or null.</summary>
	[XmlAttribute("argument")]
	[JsonProperty("argument", NullValueHandling = NullValueHandling.Ignore)]
	public string Argument { get; init; }
}