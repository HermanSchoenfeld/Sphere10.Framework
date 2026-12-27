// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>What a kind of validation rule means: its test, its message and what is wrong with its parameters.</summary>
public interface IRuleChecker {

	/// <summary>Whether the rule is checked for a field without a value. Most rules are not, because an empty field is the business of <c>required</c>.</summary>
	bool AppliesToEmpty { get; }

	/// <summary>Whether the value in the context passes the rule.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	bool IsSatisfiedBy(Rule rule, FormRuleContext context);

	/// <summary>The host's message for the rule with the parameters it has, tokens unresolved.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="messages">The host's message texts.</param>
	string GetDefaultMessage(Rule rule, FormMessages messages);

	/// <summary>The value of one of the rule's own message tokens, such as <c>{Min}</c>, or null for a token it does not know.</summary>
	/// <param name="rule">The rule.</param>
	/// <param name="token">The token's name, without its braces.</param>
	/// <param name="context">The field, its value and the form around it.</param>
	string ResolveToken(Rule rule, string token, FormRuleContext context);

	/// <summary>What is wrong with the rule's parameters as an author would read it, or null when they are sound.</summary>
	/// <param name="rule">The rule.</param>
	string GetDefinitionError(Rule rule);
}