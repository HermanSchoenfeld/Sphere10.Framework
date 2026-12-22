// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Linq;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of an <see cref="EqualToRule"/>: the value equals the named field's.</summary>
public sealed class EqualToRuleChecker : RuleCheckerBase<EqualToRule> {

	/// <inheritdoc />
	public override bool AppliesToEmpty => true;

	/// <inheritdoc />
	public override bool IsSatisfiedBy(EqualToRule rule, FormRuleContext context)
		=> context.Value == (context.Form.GetAllFields().FirstOrDefault(field => field.Id == rule.Field)?.Value ?? string.Empty);

	/// <inheritdoc />
	public override string GetDefaultMessage(EqualToRule rule, FormMessages messages) => messages.EqualTo;

	/// <inheritdoc />
	public override string ResolveToken(EqualToRule rule, string token, FormRuleContext context)
		=> token == FormMessages.OtherToken ? context.Form.GetAllFields().FirstOrDefault(field => field.Id == rule.Field)?.Label ?? rule.Field : null;

	/// <inheritdoc />
	public override string GetDefinitionError(EqualToRule rule) => string.IsNullOrWhiteSpace(rule.Field) ? "An EqualTo rule names no field" : null;
}