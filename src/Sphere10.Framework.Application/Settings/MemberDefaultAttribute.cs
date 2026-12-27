// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.ComponentModel;

namespace Sphere10.Framework.Application;

/// <summary>
/// A link in a <see cref="SettingsObject"/> member's chain of defaults. The member's links are asked in the order they are declared, the first
/// that supplies a value wins, and <see cref="DefaultValueAttribute"/> or the member's initializer applies when none does. A stored value wins
/// over the whole chain.
/// </summary>
/// <remarks>
/// <see cref="SettingsObject.RestoreDefaultValues"/> asks the links each time it runs, after the <see cref="DefaultValueAttribute"/> defaults, so
/// the constructor and the Options dialog's Reset both apply them. A link that cannot supply a value passes, and it never throws because of its
/// source. A value of another type is converted to the member's type. A value that does not convert, or that the member's setter refuses, logs
/// a warning that names the link's <see cref="Source"/> and the member but never the value, and passes. So construction, loads, saves and Reset
/// never fail because of a link. Like <see cref="DefaultValueAttribute"/>, links have no effect on properties without a setter visible to the
/// settings type, such as getter-only properties and properties whose setter is private on a base class, on private members of base classes,
/// or on a type that is not a <see cref="SettingsObject"/>.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public abstract class MemberDefaultAttribute : Attribute {

	/// <summary>Supplies the member's default, or passes to the next link.</summary>
	/// <param name="type">The member's type.</param>
	/// <param name="member">The member's name, used only in warnings.</param>
	/// <param name="value">The default, when this link supplies one.</param>
	/// <returns>Whether this link supplies a value.</returns>
	protected internal abstract bool TryGetDefault(Type type, string member, out object value);

	/// <summary>Names where this link's values come from in warnings. It never holds a value.</summary>
	protected internal virtual string Source => GetType().Name;
}
