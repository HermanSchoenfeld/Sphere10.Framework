// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Microsoft.Extensions.DependencyInjection;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of a <see cref="CustomRule"/>: the host's evaluator registered under the rule's name decides.</summary>
public sealed class CustomRuleChecker : RuleCheckerBase<CustomRule> {

	/// <inheritdoc />
	public override bool IsSatisfiedBy(CustomRule rule, FormRuleContext context) {
		// The evaluator is the host's, so a name that finds none is a fault of the host's composition and not of the visitor's value.
		var evaluator = context.Services?.GetNamedService<IFormRuleEvaluator>(rule.Name);
		if (evaluator == null)
			throw new InvalidOperationException($"The custom form rule '{rule.Name}' has no evaluator registered under that name");
		return evaluator.IsSatisfiedBy(rule, context);
	}

	/// <inheritdoc />
	public override string GetDefaultMessage(CustomRule rule, FormMessages messages) => messages.Invalid;

	/// <inheritdoc />
	public override string GetDefinitionError(CustomRule rule) => string.IsNullOrWhiteSpace(rule.Name) ? "A Custom rule has no name" : null;
}