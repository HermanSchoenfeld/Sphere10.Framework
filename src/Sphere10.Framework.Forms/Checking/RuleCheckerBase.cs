// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of one kind of validation rule.</summary>
/// <typeparam name="TRule">The kind of rule.</typeparam>
public abstract class RuleCheckerBase<TRule> : IRuleChecker where TRule : Rule {

	/// <inheritdoc />
	public virtual bool AppliesToEmpty => false;

	/// <summary>Whether the value in the context passes the rule.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	public abstract bool IsSatisfiedBy(TRule rule, FormRuleContext context);

	/// <summary>The host's message for the rule with the parameters it has, tokens unresolved.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="messages">The host's message texts.</param>
	public abstract string GetDefaultMessage(TRule rule, FormMessages messages);

	/// <summary>The value of one of the rule's own message tokens, or null for a token it does not know. None by default.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="token">The token's name, without its braces.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	public virtual string ResolveToken(TRule rule, string token, FormRuleContext context) => null;

	/// <summary>What is wrong with the rule's parameters, or null when they are sound. Sound by default.</summary>
	/// <param name="rule">The rule.</param>
	public virtual string GetDefinitionError(TRule rule) => null;

	bool IRuleChecker.IsSatisfiedBy(Rule rule, FormRuleContext context) => IsSatisfiedBy((TRule)rule, context);

	string IRuleChecker.GetDefaultMessage(Rule rule, FormMessages messages) => GetDefaultMessage((TRule)rule, messages);

	string IRuleChecker.ResolveToken(Rule rule, string token, FormRuleContext context) => ResolveToken((TRule)rule, token, context);

	string IRuleChecker.GetDefinitionError(Rule rule) => GetDefinitionError((TRule)rule);
}