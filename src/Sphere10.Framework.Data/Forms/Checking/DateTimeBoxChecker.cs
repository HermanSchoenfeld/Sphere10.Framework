// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="DateTimeBox"/>: a value is written <c>yyyy-MM-ddTHH:mm</c>, with or without seconds.</summary>
public sealed class DateTimeBoxChecker : TemporalFieldCheckerBase<DateTimeBox> {

	/// <inheritdoc />
	public override string[] ValueFormats => ["yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm", "yyyy-MM-ddTHH:mm:ss.fff", "yyyy-MM-dd HH:mm:ss"];

	/// <inheritdoc />
	public override string DefaultFormat => "d MMMM yyyy h:mm tt";

	/// <inheritdoc />
	public override string GetInvalidMessage(DateTimeBox field, FormMessages messages) => messages.InvalidDateTime;
}