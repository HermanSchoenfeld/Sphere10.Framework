// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>A field for one email address.</summary>
public class FormEmailBox : FormField {

	/// <inheritdoc />
	public override bool IsWellFormed(string value) => Tools.Mail.IsValidEmail(value);

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidEmail;
}
