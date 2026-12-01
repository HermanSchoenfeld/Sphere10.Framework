// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Globalization;
using System.Linq;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>A Bluetooth device address: 48 bits, written as six hexadecimal bytes from the most significant, separated by colons.</summary>
/// <param name="Value">The address in the low 48 bits, as Windows holds it.</param>
public readonly record struct BluetoothAddress(ulong Value) {
	/// <summary>The bits an address uses.</summary>
	public const ulong Mask = 0xFFFF_FFFF_FFFFUL;

	/// <summary>The number of bytes in an address.</summary>
	public const int Length = 6;

	/// <summary>Whether the address is zero, which Windows gives a port or record that names no device.</summary>
	public bool IsEmpty => (Value & Mask) == 0;

	/// <summary>Reads an address written with colons, dashes or no separators, such as A4:C3:F0:5B:12:9E or A4C3F05B129E.</summary>
	/// <exception cref="FormatException">The text is not six hexadecimal bytes.</exception>
	public static BluetoothAddress Parse(string text)
		=> TryParse(text, out var address) ? address : throw new FormatException($"'{text}' is not a Bluetooth address of six hexadecimal bytes.");

	/// <summary>Reads an address written with colons, dashes or no separators. Answers false for anything else.</summary>
	public static bool TryParse(string text, out BluetoothAddress address) {
		// The separators are optional, so only the twelve digits are read.
		address = default;
		if (string.IsNullOrWhiteSpace(text))
			return false;
		var digits = text.Trim().Replace(":", string.Empty).Replace("-", string.Empty);
		if (digits.Length != Length * 2 || !ulong.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
			return false;
		address = new BluetoothAddress(value);
		return true;
	}

	/// <summary>The six bytes of the address, the most significant first.</summary>
	public byte[] ToBytes() {
		// A lambda in a struct cannot read the struct, so the value is copied first.
		var value = Value;
		return Enumerable.Range(0, Length).Select(index => (byte)(value >> (40 - index * 8))).ToArray();
	}

	/// <summary>Writes the address as six hexadecimal bytes separated by colons, the most significant first.</summary>
	public override string ToString() => string.Join(":", ToBytes().Select(part => part.ToString("X2", CultureInfo.InvariantCulture)));
}
