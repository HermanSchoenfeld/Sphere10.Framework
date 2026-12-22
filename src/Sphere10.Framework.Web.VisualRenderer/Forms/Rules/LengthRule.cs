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

/// <summary>Limits the number of characters of a text value. A line break counts as one character, as it does in a browser.</summary>
public class FormLengthRule : FormRule {

	/// <summary>The fewest characters the value may have. Zero, the default, sets no lower limit.</summary>
	[XmlAttribute("min")]
	[DefaultValue(0)]
	[JsonProperty("min", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Min { get; set; }

	/// <summary>The most characters the value may have. Zero, the default, sets no upper limit.</summary>
	[XmlAttribute("max")]
	[DefaultValue(0)]
	[JsonProperty("max", DefaultValueHandling = DefaultValueHandling.Ignore)]
	public int Max { get; set; }

	/// <inheritdoc />
	public override bool IsSatisfiedBy(FormRuleContext context) {
		// Count a line break once, whichever way the value writes it.
		var length = context.Value.Replace("\r\n", "\n").Length;
		return length >= Min && (Max == 0 || length <= Max);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(FormMessages messages)
		=> Min > 0 && Max > 0 ? messages.LengthBetween : Max > 0 ? messages.LengthMax : messages.LengthMin;

	/// <inheritdoc />
	public override string ResolveToken(string token, FormRuleContext context)
		=> token switch {
			FormMessages.MinToken => Min.ToString(CultureInfo.InvariantCulture),
			FormMessages.MaxToken => Max.ToString(CultureInfo.InvariantCulture),
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError()
		=> Min < 0 || Max < 0 || Min == 0 && Max == 0 || Max > 0 && Min > Max ? $"A Length rule has no usable limits (min {Min}, max {Max})" : null;
}
