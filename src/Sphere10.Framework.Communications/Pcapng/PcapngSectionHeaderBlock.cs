// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// The block that begins a section of a PCAPNG file. The blocks after it, up to the next section header, are in its byte order and
/// number their interfaces from zero. The byte-order magic is not a field, because the serializer writes it and checks it.
/// </summary>
/// <param name="MajorVersion">The format's major version, which is 1.</param>
/// <param name="MinorVersion">The format's minor version, which is 0.</param>
/// <param name="SectionLength">The bytes of the section's blocks after this one, or <see cref="UnspecifiedLength"/>.</param>
/// <param name="Options">The section's options, such as <see cref="ApplicationOption"/>, or empty for none.</param>
public sealed record PcapngSectionHeaderBlock(ushort MajorVersion, ushort MinorVersion, long SectionLength, PcapngOption[] Options)
	: PcapngBlock(PcapngBlockType.SectionHeader) {
	/// <summary>The option that names the program that wrote the section (shb_userappl), as text.</summary>
	public const ushort ApplicationOption = 4;

	/// <summary>The section length of a section whose writer did not know it in advance.</summary>
	public const long UnspecifiedLength = -1;
}
