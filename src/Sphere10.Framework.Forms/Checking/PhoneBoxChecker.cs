// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="PhoneBox"/>: a value matches <see cref="PhoneBox.Pattern"/>.</summary>
public sealed class PhoneBoxChecker : FieldCheckerBase<PhoneBox> {

	/// <inheritdoc />
	public override bool IsWellFormed(PhoneBox field, string value) => PatternRuleChecker.IsWholeMatch(value, PhoneBox.Pattern);

	/// <inheritdoc />
	public override string GetInvalidMessage(PhoneBox field, FormMessages messages) => messages.InvalidPhone;
}