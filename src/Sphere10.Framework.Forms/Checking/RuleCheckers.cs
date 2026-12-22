// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>Finds the checker of a rule's kind and writes a rule's message.</summary>
public static class RuleCheckers {
	private static readonly Dictionary<Type, IRuleChecker> ByKind = new() {
		[typeof(LengthRule)] = new LengthRuleChecker(),
		[typeof(PatternRule)] = new PatternRuleChecker(),
		[typeof(RangeRule)] = new RangeRuleChecker(),
		[typeof(CountRule)] = new CountRuleChecker(),
		[typeof(EqualToRule)] = new EqualToRuleChecker(),
		[typeof(FileRule)] = new FileRuleChecker(),
		[typeof(CustomRule)] = new CustomRuleChecker()
	};

	/// <summary>The checker of a rule's kind.</summary>
	/// <param name="rule">The rule.</param>
	/// <exception cref="NotSupportedException">The rule is of a kind no checker knows.</exception>
	public static IRuleChecker For(Rule rule) {
		ArgumentNullException.ThrowIfNull(rule);
		return ByKind.TryGetValue(rule.GetType(), out var checker) ? checker : throw new NotSupportedException($"A form rule of type {rule.GetType().Name} has no checker");
	}

	/// <summary>The message a visitor reads when the rule fails, with every token resolved.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	public static string GetMessage(Rule rule, FormRuleContext context) {
		var checker = For(rule);
		var template = string.IsNullOrEmpty(rule.Message) ? checker.GetDefaultMessage(rule, context.Messages) : rule.Message;
		return context.Messages.Resolve(template, context.Field, token => checker.ResolveToken(rule, token, context));
	}
}