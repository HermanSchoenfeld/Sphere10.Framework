// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of an <see cref="EmailBox"/>: a value is one email address.</summary>
public sealed class EmailBoxChecker : FieldCheckerBase<EmailBox> {

	/// <inheritdoc />
	public override bool IsWellFormed(EmailBox field, string value) => Tools.Mail.IsValidEmail(value);

	/// <inheritdoc />
	public override string GetInvalidMessage(EmailBox field, FormMessages messages) => messages.InvalidEmail;
}