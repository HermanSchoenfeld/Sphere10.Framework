// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;

namespace Sphere10.Framework;

public static class GenericParser {

	public static bool TryParse<T>(string input, out T value) {
		if (TryParse(typeof(T), input, out var objValue)) {
			value = (T)objValue;
			return true;
		}
		value = default;
		return false;
	}

	public static T Parse<T>(string input) {
		if (!TryParse<T>(input, out var value))
			throw new FormatException((input == null ? "Null string" : $"String '{input}'") + $" could not be parsed into an {typeof(T).Name}");
		return value;
	}

	/// <summary>
	/// Parses text that was written under a given culture, such as the invariant text of a stored value.
	/// </summary>
	public static T Parse<T>(string input, CultureInfo culture) {
		if (!TryParse(typeof(T), input, culture, out var value))
			throw new FormatException((input == null ? "Null string" : $"String '{input}'") + $" could not be parsed into an {typeof(T).Name}");
		return (T)value;
	}

	public static T SafeParse<T>(this string input, T defaultValue = default) {
		if (!TryParse<T>(input, out var value))
			return defaultValue;
		return value;
	}

	public static bool TryParse(Type type, string input, out object value) {
		// Special case: when input is empty and T is nullable, then parsed correctly as null
		if (input == string.Empty && type.IsNullable()) {
			value = default;
			return true;
			// Note: the NULL case is handled by nullable converter
		}

		// Use component model type convertors
		var converter = TypeDescriptorEx.GetConverter(type);
		if (converter != null && converter.IsValid(input)) {
			value = converter.ConvertFromString(input);
			return true;
		}

		// Try enum 
		if (type.IsEnum)
			if (Enum.TryParse(type, input, out value))
				return true;

		value = default;
		return false;
	}

	/// <summary>
	/// Parses text that was written under a given culture. The other overloads read numbers and dates as the thread's culture writes them.
	/// </summary>
	public static bool TryParse(Type type, string input, CultureInfo culture, out object value) {
		Guard.ArgumentNotNull(type, nameof(type));
		Guard.ArgumentNotNull(culture, nameof(culture));

		// Special case: when input is empty and T is nullable, then parsed correctly as null
		if (input == string.Empty && type.IsNullable()) {
			value = default;
			return true;
		}

		// Use component model type convertors, which refuse text by throwing
		var converter = TypeDescriptorEx.GetConverter(type);
		if (converter != null && converter.CanConvertFrom(typeof(string))) {
			try {
				value = converter.ConvertFromString(null, culture, input);
				return true;
			} catch (Exception) {
				// Not text of this type
			}
		}

		// Try enum
		if (type.IsEnum)
			if (Enum.TryParse(type, input, out value))
				return true;

		value = default;
		return false;
	}

	public static object Parse(Type type, string input) {
		if (!TryParse(type, input, out var value))
			throw new FormatException((input == null ? "Null string" : $"String '{input}'") + $" could not be parsed into an {type.Name}");
		return value;
	}

	public static object SafeParse(Type type, string input) {
		TryParse(type, input, out var value);
		return value;
	}

}

