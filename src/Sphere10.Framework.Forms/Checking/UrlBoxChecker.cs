// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using Sphere10.Framework.Web.VisualRenderer.Forms;

namespace Sphere10.Framework.Forms;

/// <summary>The checks of a <see cref="UrlBox"/>: a value is an absolute http or https address.</summary>
public sealed class UrlBoxChecker : FieldCheckerBase<UrlBox> {

	/// <inheritdoc />
	public override bool IsWellFormed(UrlBox field, string value)
		=> Uri.TryCreate(value, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);

	/// <inheritdoc />
	public override string GetInvalidMessage(UrlBox field, FormMessages messages) => messages.InvalidUrl;
}