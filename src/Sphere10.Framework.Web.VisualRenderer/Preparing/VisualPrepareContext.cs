// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Immutable;

namespace Sphere10.Framework.Web.VisualRenderer;

/// <summary>
/// What a host tells the preparers about one drawing: its services and the values each kind of preparer reads, such as the values a form is
/// filled in with. It is immutable, so one context can be shared by every preparer of a page.
/// </summary>
public sealed record VisualPrepareContext {

	/// <summary>A context with no services and no values.</summary>
	public static VisualPrepareContext Empty { get; } = new();

	/// <summary>The host's services, or null for none.</summary>
	public IServiceProvider Services { get; init; }

	/// <summary>The values the preparers read, one of each type.</summary>
	public ImmutableDictionary<Type, object> Values { get; init; } = ImmutableDictionary<Type, object>.Empty;

	/// <summary>A copy with a value of its type set, replacing any it held.</summary>
	/// <typeparam name="T">The value's type, by which a preparer finds it.</typeparam>
	/// <param name="value">The value.</param>
	public VisualPrepareContext With<T>(T value) where T : class => this with { Values = Values.SetItem(typeof(T), value) };

	/// <summary>The value of a type, or null when the context holds none.</summary>
	/// <typeparam name="T">The value's type.</typeparam>
	public T Get<T>() where T : class => Values.TryGetValue(typeof(T), out var value) ? (T)value : null;
}