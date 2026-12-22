// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of a <see cref="RangeRule"/>: the value lies within the limits, compared as its field compares values.</summary>
public sealed class RangeRuleChecker : RuleCheckerBase<RangeRule> {

	/// <inheritdoc />
	public override bool IsSatisfiedBy(RangeRule rule, FormRuleContext context) {
		// Read the value as the field reads its own values.
		var checker = FieldCheckers.For(context.Field);
		if (!checker.TryGetComparable(context.Field, context.Value, out var value))
			return true;
		// Compare it with each limit the rule has.
		var aboveMin = string.IsNullOrEmpty(rule.Min) || !checker.TryGetComparable(context.Field, rule.Min, out var min) || value.CompareTo(min) >= 0;
		var belowMax = string.IsNullOrEmpty(rule.Max) || !checker.TryGetComparable(context.Field, rule.Max, out var max) || value.CompareTo(max) <= 0;
		return aboveMin && belowMax;
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(RangeRule rule, FormMessages messages)
		=> !string.IsNullOrEmpty(rule.Min) && !string.IsNullOrEmpty(rule.Max) ? messages.RangeBetween : !string.IsNullOrEmpty(rule.Max) ? messages.RangeMax : messages.RangeMin;

	/// <inheritdoc />
	public override string ResolveToken(RangeRule rule, string token, FormRuleContext context)
		=> token switch {
			FormMessages.MinToken => FieldCheckers.For(context.Field).FormatForReading(context.Field, rule.Min ?? string.Empty),
			FormMessages.MaxToken => FieldCheckers.For(context.Field).FormatForReading(context.Field, rule.Max ?? string.Empty),
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError(RangeRule rule)
		=> string.IsNullOrEmpty(rule.Min) && string.IsNullOrEmpty(rule.Max) ? "A Range rule has neither a min nor a max" : null;
}