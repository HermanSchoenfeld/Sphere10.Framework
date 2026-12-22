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

/// <summary>The checks of a drop-down or radio list: a value is one of the options, once the field has any.</summary>
public sealed class ChoiceFieldChecker : FieldCheckerBase<ChoiceField> {

	/// <inheritdoc />
	public override bool IsWellFormed(ChoiceField field, string value) => field.Options is not { Length: > 0 } || field.Options.Any(option => option.Value == value);

	/// <inheritdoc />
	public override string GetInvalidMessage(ChoiceField field, FormMessages messages) => messages.InvalidOption;
}