// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Text.RegularExpressions;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The meaning of a <see cref="PatternRule"/>: the value matches the expression as a whole, as a browser's <c>pattern</c> decides it.</summary>
public sealed class PatternRuleChecker : RuleCheckerBase<PatternRule> {

	/// <summary>
	/// The longest a value is matched against a pattern. An author writes the pattern and a visitor the value, and some patterns take
	/// time that grows without bound on some values, so a match that takes longer than this counts as no match.
	/// </summary>
	public static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(250);

	/// <inheritdoc />
	public override bool IsSatisfiedBy(PatternRule rule, FormRuleContext context) => IsWholeMatch(context.Value, rule.Value);

	/// <inheritdoc />
	public override string GetDefaultMessage(PatternRule rule, FormMessages messages) => messages.Invalid;

	/// <inheritdoc />
	public override string GetDefinitionError(PatternRule rule) {
		// The expression and its message are both the author's to write.
		if (string.IsNullOrEmpty(rule.Value))
			return "A Pattern rule has no value";
		if (string.IsNullOrWhiteSpace(rule.Message))
			return $"The Pattern rule '{rule.Value}' has no message, and no default can describe a regular expression";
		// An expression that does not compile would fail every value.
		try {
			_ = new Regex($"^(?:{rule.Value})$", RegexOptions.ECMAScript);
			return null;
		} catch (ArgumentException error) {
			return $"The Pattern rule '{rule.Value}' is not a regular expression ({error.Message})";
		}
	}

	/// <summary>
	/// Whether a value matches a pattern as a whole, as a browser's <c>pattern</c> attribute decides it. The pattern is read in the
	/// ECMAScript flavour, and a match that takes longer than <see cref="MatchTimeout"/> is no match.
	/// </summary>
	/// <param name="value">The value to check.</param>
	/// <param name="pattern">The regular expression, without anchors.</param>
	public static bool IsWholeMatch(string value, string pattern) {
		// A pattern that backtracks without end on this value must not hold up its caller, so running out of time fails the value.
		try {
			return Regex.IsMatch(value ?? string.Empty, $"^(?:{pattern})$", RegexOptions.ECMAScript, MatchTimeout);
		} catch (RegexMatchTimeoutException) {
			return false;
		}
	}
}