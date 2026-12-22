// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>A field for a date with a time of day, stored as <c>yyyy-MM-ddTHH:mm:ss</c> or, as a browser posts it, without seconds.</summary>
public class FormDateTimeBox : FormTemporalField {

	/// <inheritdoc />
	public override string[] ValueFormats => ["yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss"];

	/// <inheritdoc />
	public override string DefaultFormat => "d MMMM yyyy h:mm tt";

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidDateTime;
}
