// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// A named set of rules, declared once and shared by every field whose <c>validation</c> attribute names it. A form declares its
/// own sets beside its data sources, and a host registers sets for all its forms under their names
/// (<c>services.AddNamedSingleton&lt;FormValidationRules&gt;("Postcode", ...)</c>).
/// </summary>
[JsonObject(MemberSerialization.OptIn)]
public class FormValidationRules {

	/// <summary>The name fields refer to the set by.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; set; }

	/// <summary>The rules of the set, applied in this order.</summary>
	[XmlElement("Length", typeof(FormLengthRule))]
	[XmlElement("Pattern", typeof(FormPatternRule))]
	[XmlElement("Range", typeof(FormRangeRule))]
	[XmlElement("Count", typeof(FormCountRule))]
	[XmlElement("EqualTo", typeof(FormEqualToRule))]
	[XmlElement("File", typeof(FormFileRule))]
	[XmlElement("Custom", typeof(FormCustomRule))]
	[JsonProperty("rules")]
	public FormRule[] Rules { get; set => field = value ?? Array.Empty<FormRule>(); } = Array.Empty<FormRule>();
}
