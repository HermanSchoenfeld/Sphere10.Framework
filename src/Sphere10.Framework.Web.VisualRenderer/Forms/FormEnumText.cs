// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;

namespace Sphere10.Framework.Web.VisualRenderer.Forms;

/// <summary>
/// Converts the enumerations of a form definition to and from the text of an XML attribute. The text is the value's name in camel
/// case, as JSON writes it, and it is read without regard to case, so a definition written for SH2 (<c>display="Always"</c>) still loads.
/// </summary>
internal static class FormEnumText {

	/// <summary>The attribute text of a value, or null for the default value, whose attribute is left out.</summary>
	/// <typeparam name="TEnum">The enumeration.</typeparam>
	/// <param name="value">The value to write.</param>
	public static string Write<TEnum>(TEnum value)
		where TEnum : struct, Enum
		=> EqualityComparer<TEnum>.Default.Equals(value, default) ? null : value.ToString().ToCamelCase();

	/// <summary>The value an attribute text names, or the default value for a missing attribute.</summary>
	/// <typeparam name="TEnum">The enumeration.</typeparam>
	/// <param name="text">The attribute text, or null.</param>
	public static TEnum Read<TEnum>(string text)
		where TEnum : struct, Enum {
		// A missing attribute is the default value.
		if (string.IsNullOrWhiteSpace(text))
			return default;

		// Any other text has to name a value, so that a misspelt one is reported and not taken for the default.
		Guard.Ensure(Tools.Enums.TryParseEnum(typeof(TEnum), text, true, out var value), $"'{text}' is not a value of {typeof(TEnum).Name}");
		return (TEnum)value;
	}
}
