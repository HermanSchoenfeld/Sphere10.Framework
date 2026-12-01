// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Text;

namespace Sphere10.Framework.Communications;

/// <summary>
/// One option of a PCAPNG block, as the file holds it. What a code means depends on the kind of block, so each block record names the codes
/// of its own options. A number in a value is in the byte order of the option's section, and a text is UTF-8.
/// </summary>
/// <param name="Code">Which option this is, among those of its kind of block.</param>
/// <param name="Value">The value's bytes, without the zeros that follow them in the file.</param>
public sealed record PcapngOption(ushort Code, byte[] Value) {
	/// <summary>The code that ends a block's options. <see cref="PcapngOptionsSerializer"/> writes and reads it, and it is never one of a block's options.</summary>
	public const ushort EndOfOptions = 0;

	/// <summary>A comment on the block (opt_comment), which a block of any kind may carry.</summary>
	public const ushort Comment = 1;

	/// <summary>The most bytes a value holds, because its length is written in 16 bits.</summary>
	public const int MaximumValueBytes = ushort.MaxValue;

	/// <summary>An option whose value is this text. A text longer than a value holds is cut to the whole characters that fit.</summary>
	public static PcapngOption FromText(ushort code, string text) => new(code, Encoding.UTF8.GetBytes(text.TruncateToByteCount(Encoding.UTF8, MaximumValueBytes)));

	/// <summary>The value as text, without the zero some writers end it with and without the spaces around it.</summary>
	public string ToText() => Encoding.UTF8.GetString(Value).TrimEnd('\0').Trim();
}
