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

/// <summary>The meaning of a <see cref="CountRule"/>: between <c>min</c> and <c>max</c> options of a check list are chosen.</summary>
public sealed class CountRuleChecker : RuleCheckerBase<CountRule> {

	/// <inheritdoc />
	public override bool AppliesToEmpty => true;

	/// <inheritdoc />
	public override bool IsSatisfiedBy(CountRule rule, FormRuleContext context) {
		var count = CheckList.Split(context.Value).Length;
		return count >= rule.Min && (rule.Max == 0 || count <= rule.Max);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(CountRule rule, FormMessages messages)
		=> rule.Min > 0 && rule.Max > 0 ? messages.CountBetween : rule.Max > 0 ? messages.CountMax : messages.CountMin;

	/// <inheritdoc />
	public override string ResolveToken(CountRule rule, string token, FormRuleContext context)
		=> token switch {
			FormMessages.MinToken => rule.Min.ToString(CultureInfo.InvariantCulture),
			FormMessages.MaxToken => rule.Max.ToString(CultureInfo.InvariantCulture),
			_ => null
		};

	/// <inheritdoc />
	public override string GetDefinitionError(CountRule rule)
		=> rule.Min < 0 || rule.Max < 0 || rule.Min == 0 && rule.Max == 0 || rule.Max > 0 && rule.Min > rule.Max
			? $"A Count rule has no usable limits (min {rule.Min}, max {rule.Max})"
			: null;
}