// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Application;

/// <summary>A field for a time of day, stored as <c>HH:mm:ss</c> or, as a browser posts it, <c>HH:mm</c>.</summary>
public class FormTimeBox : FormTemporalField {

	/// <inheritdoc />
	public override string[] ValueFormats => ["HH:mm:ss", "HH:mm", "HH:mm:ss.fff"];

	/// <inheritdoc />
	public override string DefaultFormat => "h:mm tt";

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidTime;
}
