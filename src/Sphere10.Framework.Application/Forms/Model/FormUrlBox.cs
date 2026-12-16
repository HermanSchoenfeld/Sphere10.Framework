// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Application;

/// <summary>A field for one web address, which has to be absolute and use http or https.</summary>
public class FormUrlBox : FormField {

	/// <inheritdoc />
	public override bool IsWellFormed(string value)
		=> Uri.TryCreate(value, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);

	/// <inheritdoc />
	public override string GetInvalidMessage(FormMessages messages) => messages.InvalidUrl;
}
