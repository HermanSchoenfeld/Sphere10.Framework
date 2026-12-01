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
/// A future whose value is fetched lazily through a delegate and which can be invalidated by client. By invalidating the value, the future re-loads the value on the subsequent request.
/// </summary>
/// <remarks>A type that owns its own loading derives from <see cref="ReloadableBase{T}"/> and overrides its load hook instead.</remarks>
/// <typeparam name="T"></typeparam>
public class Reloadable<T> : ReloadableBase<T> {
	private readonly Func<T> _loader;

	/// <summary>Creates a future that loads its value through <paramref name="valueLoader"/>.</summary>
	public Reloadable(Func<T> valueLoader) => _loader = valueLoader;

	/// <summary>Creates a future that loads its value through <paramref name="valueLoader"/>.</summary>
	public static Reloadable<T> From(Func<T> valueLoader) => new(valueLoader);

	/// <summary>Loads the value by calling the delegate.</summary>
	protected override T Load() => _loader();
}
