// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>
/// A check of the product's own, which a form uses through a <see cref="CustomRule"/> of the name the evaluator is registered
/// under (<c>services.AddNamedSingleton&lt;IFormRuleEvaluator&gt;("abn", ...)</c>).
/// </summary>
public interface IFormRuleEvaluator {

	/// <summary>Whether the value in the context passes the rule.</summary>
	/// <param name="rule">The rule as the form writes it, with its argument.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	bool IsSatisfiedBy(CustomRule rule, FormRuleContext context);
}
