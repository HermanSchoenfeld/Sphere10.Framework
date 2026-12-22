// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="NumberBox"/>: a value is a number written with a point for its decimals.</summary>
public sealed class NumberBoxChecker : FieldCheckerBase<NumberBox> {

	/// <inheritdoc />
	public override bool IsWellFormed(NumberBox field, string value) => TryGetComparable(field, value, out _);

	/// <inheritdoc />
	public override string GetInvalidMessage(NumberBox field, FormMessages messages) => messages.InvalidNumber;
}