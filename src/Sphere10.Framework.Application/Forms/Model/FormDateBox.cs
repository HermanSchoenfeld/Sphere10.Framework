// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>A field for a calendar date, stored as <c>yyyy-MM-dd</c>.</summary>
public class FormDateBox : FormTemporalField {

	/// <inheritdoc />
	public override string[] ValueFormats => ["yyyy-MM-dd"];

	/// <inheritdoc />
	public override string DefaultFormat => "d MMMM yyyy";

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidDate;
}
