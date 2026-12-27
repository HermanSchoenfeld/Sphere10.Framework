// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="CheckBox"/>: a value is <see cref="CheckBox.TrueValue"/> or <see cref="CheckBox.FalseValue"/>.</summary>
public sealed class CheckBoxChecker : FieldCheckerBase<CheckBox> {

	/// <inheritdoc />
	public override bool IsWellFormed(CheckBox field, string value) => value is CheckBox.TrueValue or CheckBox.FalseValue;

	/// <inheritdoc />
	public override string GetInvalidMessage(CheckBox field, FormMessages messages) => messages.InvalidOption;

	/// <summary>The words a form drawn as answers shows for the value, by the field's convention.</summary>
	/// <param name="field">The field.</param>
	public static string GetDisplayText(CheckBox field)
		=> field.Convention switch {
			FormCheckBoxDisplayConvention.TrueFalse => field.Checked ? "True" : "False",
			FormCheckBoxDisplayConvention.OpenClosed => field.Checked ? "Open" : "Closed",
			FormCheckBoxDisplayConvention.EnabledDisabled => field.Checked ? "Enabled" : "Disabled",
			FormCheckBoxDisplayConvention.OnOff => field.Checked ? "On" : "Off",
			FormCheckBoxDisplayConvention.OneZero => field.Checked ? "One" : "Zero",
			FormCheckBoxDisplayConvention.ActivatedDeactivated => field.Checked ? "Activated" : "Deactivated",
			_ => field.Checked ? "Yes" : "No"
		};
}