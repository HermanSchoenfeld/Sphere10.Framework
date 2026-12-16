// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>A field for a phone number, written with digits, spaces, brackets, dots and hyphens and an optional leading plus.</summary>
public class FormPhoneBox : FormField {

	/// <summary>
	/// The pattern a phone number matches as a whole, written in the subset of regular expressions that .NET and a browser share, so
	/// that a renderer can hand it to the page unchanged.
	/// </summary>
	public const string Pattern = @"\+?[0-9][0-9 ().\-]{4,23}";

	/// <inheritdoc />
	public override bool IsWellFormed(string value) => FormPatternRule.IsWholeMatch(value, Pattern);

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidPhone;
}
