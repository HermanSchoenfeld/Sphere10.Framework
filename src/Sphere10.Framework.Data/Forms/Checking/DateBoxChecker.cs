// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="DateBox"/>: a value is written <c>yyyy-MM-dd</c> and read as <c>d MMMM yyyy</c>.</summary>
public sealed class DateBoxChecker : TemporalFieldCheckerBase<DateBox> {

	/// <inheritdoc />
	public override string[] ValueFormats => ["yyyy-MM-dd"];

	/// <inheritdoc />
	public override string DefaultFormat => "d MMMM yyyy";

	/// <inheritdoc />
	public override string GetInvalidMessage(DateBox field, FormMessages messages) => messages.InvalidDate;
}