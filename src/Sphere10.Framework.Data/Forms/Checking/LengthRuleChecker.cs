// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Globalization;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of a <see cref="LengthRule"/>: the value has between <c>min</c> and <c>max</c> characters, a line break counted once.</summary>
public sealed class LengthRuleChecker : RuleCheckerBase<LengthRule> {

	/// <inheritdoc />
	public override bool IsSatisfiedBy(LengthRule rule, FormRuleContext context) {
		// Count a line break once, whichever way the value writes it.
		var length = context.Value.Replace("\r\n", "\n").Length;
		return length >= rule.Min && (rule.Max == 0 || length <= rule.Max);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(LengthRule rule, FormMessages messages)
		=> rule.Min > 0 && rule.Max > 0 ? messages.LengthBetween : rule.Max > 0 ? messages.LengthMax : messages.LengthMin;

	/// <inheritdoc />
	public override string ResolveToken(LengthRule rule, string token, FormRuleContext context)
		=> token switch {
			FormMessages.MinToken => rule.Min.ToString(CultureInfo.InvariantCulture),
			FormMessages.MaxToken => rule.Max.ToString(CultureInfo.InvariantCulture),
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError(LengthRule rule)
		=> rule.Min < 0 || rule.Max < 0 || rule.Min == 0 && rule.Max == 0 || rule.Max > 0 && rule.Min > rule.Max
			? $"A Length rule has no usable limits (min {rule.Min}, max {rule.Max})"
			: null;
}