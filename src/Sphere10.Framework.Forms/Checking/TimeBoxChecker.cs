// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.


using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="TimeBox"/>: a value is written <c>HH:mm</c>, with or without seconds, and read as <c>h:mm tt</c>.</summary>
public sealed class TimeBoxChecker : TemporalFieldCheckerBase<TimeBox> {

	/// <inheritdoc />
	public override string[] ValueFormats => ["HH:mm:ss", "HH:mm", "HH:mm:ss.fff"];

	/// <inheritdoc />
	public override string DefaultFormat => "h:mm tt";

	/// <inheritdoc />
	public override string GetInvalidMessage(TimeBox field, FormMessages messages) => messages.InvalidTime;
}