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

/// <summary>A named set of rules that fields share by naming it in their <c>validation</c> attribute.</summary>
[JsonObject(MemberSerialization.OptIn)]
public sealed record ValidationRules {

	/// <summary>The name fields use.</summary>
	[XmlAttribute("name")]
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	public string Name { get; init; }

	/// <summary>The rules, which apply in order.</summary>
	[XmlElement("Length", typeof(LengthRule))]
	[XmlElement("Pattern", typeof(PatternRule))]
	[XmlElement("Range", typeof(RangeRule))]
	[XmlElement("Count", typeof(CountRule))]
	[XmlElement("EqualTo", typeof(EqualToRule))]
	[XmlElement("File", typeof(FileRule))]
	[XmlElement("Custom", typeof(CustomRule))]
	[JsonProperty("rules")]
	public Rule[] Rules { get; init; } = [];
}
