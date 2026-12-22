// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.ComponentModel;
using System.Globalization;
using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>Limits how many options of a check list may be chosen. It is checked for an empty list as well, so a minimum of one asks for a choice.</summary>
public class FormCountRule : FormRule {

	/// <summary>The fewest options that may be chosen. Zero, the default, sets no lower limit.</summary>
	[XmlAttribute("min")]
	[DefaultValue(0)]
	[JsonProperty("min", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Min { get; set; }

	/// <summary>The most options that may be chosen. Zero, the default, sets no upper limit.</summary>
	[XmlAttribute("max")]
	[DefaultValue(0)]
	[JsonProperty("max", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Max { get; set; }

	/// <inheritdoc />
	public override bool AppliesToEmpty => true;

	/// <inheritdoc />
	public override bool IsSatisfiedBy(FormRuleContext context) {
		// The value holds one chosen option per line.
		var count = FormValues.SplitList(context.Value).Length;
		return count >= Min && (Max == 0 || count <= Max);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(FormMessages messages)
		=> Min > 0 && Max > 0 ? messages.CountBetween : Max > 0 ? messages.CountMax : messages.CountMin;

	/// <inheritdoc />
	public override string ResolveToken(string token, FormRuleContext context)
		=> token switch {
			FormMessages.MinToken => Min.ToString(CultureInfo.InvariantCulture),
			FormMessages.MaxToken => Max.ToString(CultureInfo.InvariantCulture),
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError()
		=> Min < 0 || Max < 0 || Min == 0 && Max == 0 || Max > 0 && Min > Max ? $"A Count rule has no usable limits (min {Min}, max {Max})" : null;
}
