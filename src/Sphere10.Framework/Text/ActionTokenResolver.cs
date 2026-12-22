// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework;

/// <summary>
/// An <see cref="ITokenResolver"/> that answers tokens through a function, for a caller that builds a <see cref="StringFormatter"/> from
/// what it has at hand, such as a dictionary of values or the columns of a row.
/// </summary>
public sealed class ActionTokenResolver : ITokenResolver {
	private readonly Func<string, object> _resolve;

	/// <summary>Creates the resolver.</summary>
	/// <param name="resolve">Returns the value of a token, or null for a token it does not know.</param>
	public ActionTokenResolver(Func<string, object> resolve) {
		Guard.ArgumentNotNull(resolve, nameof(resolve));
		_resolve = resolve;
	}

	/// <inheritdoc />
	public bool TryResolve(string token, out object value) {
		value = _resolve(token);
		return value != null;
	}
}
