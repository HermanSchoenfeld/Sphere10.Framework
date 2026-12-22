// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Xml.Serialization;
using Newtonsoft.Json;

namespace Sphere10.Framework.Application;

/// <summary>
/// Limits a value to a range. The limits are written in the invariant format of the field they apply to, so a number box takes
/// numbers and a date box takes dates. A value the field cannot read passes, because the field reports that itself.
/// </summary>
public class FormRangeRule : FormRule {

	/// <summary>The lowest value allowed, or null for no lower limit.</summary>
	[XmlAttribute("min")]
	[JsonProperty("min", NullValueHandling = NullValueHandling.Ignore)]
	public string Min { get; set; }

	/// <summary>The highest value allowed, or null for no upper limit.</summary>
	[XmlAttribute("max")]
	[JsonProperty("max", NullValueHandling = NullValueHandling.Ignore)]
	public string Max { get; set; }

	/// <inheritdoc />
	public override bool IsSatisfiedBy(FormRuleContext context) {
		// Read the value as the field reads its own values.
		if (!context.Field.TryGetComparable(context.Value, out var value))
			return true;

		// Compare it with each limit the rule has.
		var aboveMin = string.IsNullOrEmpty(Min) || !context.Field.TryGetComparable(Min, out var min) || value.CompareTo(min) >= 0;
		var belowMax = string.IsNullOrEmpty(Max) || !context.Field.TryGetComparable(Max, out var max) || value.CompareTo(max) <= 0;
		return aboveMin && belowMax;
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(FormMessages messages)
		=> !string.IsNullOrEmpty(Min) && !string.IsNullOrEmpty(Max) ? messages.RangeBetween : !string.IsNullOrEmpty(Max) ? messages.RangeMax : messages.RangeMin;

	/// <inheritdoc />
	public override string ResolveToken(string token, FormRuleContext context)
		=> token switch {
			FormMessages.MinToken => context.Field.FormatForReading(Min ?? string.Empty),
			FormMessages.MaxToken => context.Field.FormatForReading(Max ?? string.Empty),
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError() => string.IsNullOrEmpty(Min) && string.IsNullOrEmpty(Max) ? "A Range rule has neither a min nor a max" : null;
}
