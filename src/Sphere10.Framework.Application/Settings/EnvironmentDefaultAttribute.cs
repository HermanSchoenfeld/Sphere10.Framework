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
/// Names an environment variable that can supply a <see cref="SettingsObject"/> member's default, as a link in the member's chain of defaults.
/// The order is the stored value, then each <see cref="MemberDefaultAttribute"/> such as this one in declared order, then
/// <see cref="DefaultValueAttribute"/>, then the member's initializer.
/// </summary>
/// <remarks>
/// An unset or empty variable passes to the next link. So does one whose text does not convert, whose member type has no converter from text,
/// or whose number is not a named value of an enumeration that is not <see cref="FlagsAttribute"/>, after a warning in <see cref="SystemLog"/>
/// that names the variable, the member and the type but never the text. Nothing throws because of a variable. The text is converted to the
/// member's type with that type's converter and the invariant culture. A <see cref="TypeConverterAttribute"/> on the type is used, and one on
/// the member is not, as for <see cref="DefaultValueAttribute"/>. A member marked <see cref="EncryptedStringAttribute"/> takes the variable's
/// clear text, and providers encrypt it only when the record is saved.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class EnvironmentDefaultAttribute : MemberDefaultAttribute {

	/// <summary>Names the variable to read.</summary>
	/// <param name="variable">The environment variable's name, such as <c>MYAPP_ADMIN_PASSWORD</c>.</param>
	public EnvironmentDefaultAttribute(string variable) {
		Guard.ArgumentNotNullOrWhitespace(variable, nameof(variable));
		Variable = variable;
	}

	/// <summary>The environment variable's name.</summary>
	public string Variable { get; }

	/// <inheritdoc />
	protected internal override string Source => $"environment variable '{Variable}'";

	/// <summary>Reads the variable and converts it to <paramref name="type"/>, or passes when it is unset, empty or does not convert.</summary>
	protected internal override bool TryGetDefault(Type type, string member, out object value) {
		Guard.ArgumentNotNull(type, nameof(type));
		// An unset variable and an empty one pass to the next link
		value = null;
		var text = Environment.GetEnvironmentVariable(Variable);
		if (string.IsNullOrEmpty(text))
			return false;
		if (type.IsAssignableFrom(typeof(string))) {
			value = text;
			return true;
		}

		// Other types parse the text with the converter of their type, which covers nullable types, enumeration names and a [TypeConverter] on the type
		try {
			var converter = TypeDescriptor.GetConverter(type);
			if (!converter.CanConvertFrom(typeof(string))) {
				SystemLog.Warning(nameof(EnvironmentDefaultAttribute), nameof(TryGetDefault),
					$"The environment variable '{Variable}' cannot supply '{member}', because {type.Name} cannot be converted from text. The next default applies.");
				return false;
			}
			value = converter.ConvertFromInvariantString(text);
		} catch (Exception exception) when (exception is not OutOfMemoryException) {
			// The text may be a secret, so neither it nor the converter's message, which may repeat it, reaches the log, whatever the converter threw
			SystemLog.Warning(nameof(EnvironmentDefaultAttribute), nameof(TryGetDefault),
				$"The environment variable '{Variable}' does not hold a valid {type.Name} for '{member}'. The next default applies.");
			value = null;
			return false;
		}

		// An enumeration's converter reads any number, so a number that names no value passes, unless the enumeration combines flags
		if ((Nullable.GetUnderlyingType(type) ?? type) is { IsEnum: true } enumeration && !enumeration.IsDefined(typeof(FlagsAttribute), false) && value is not null
			&& !Enum.IsDefined(enumeration, value)) {
			SystemLog.Warning(nameof(EnvironmentDefaultAttribute), nameof(TryGetDefault),
				$"The environment variable '{Variable}' does not hold a named {enumeration.Name} for '{member}'. The next default applies.");
			value = null;
			return false;
		}
		return true;
	}
}
