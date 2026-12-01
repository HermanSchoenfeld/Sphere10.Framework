// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// The block that describes a place packets were captured. A section numbers its interface descriptions from zero in the order it holds
/// them, and a packet block names its interface by that number. <see cref="PcapngInterface"/> is the same description with its options
/// read out.
/// </summary>
/// <param name="LinkType">What each of the interface's packets begins with, as a PCAPNG link type (1 Ethernet, 105 IEEE 802.11, 101 raw IP).</param>
/// <param name="SnapLength">The most bytes captured of each packet, or zero for no limit.</param>
/// <param name="Options">The interface's options, such as <see cref="NameOption"/>, or empty for none.</param>
public sealed record PcapngInterfaceDescriptionBlock(ushort LinkType, uint SnapLength, PcapngOption[] Options)
	: PcapngBlock(PcapngBlockType.InterfaceDescription) {
	/// <summary>The option that holds the interface's name (if_name), as text.</summary>
	public const ushort NameOption = 2;

	/// <summary>The option that holds a longer description of the interface (if_description), as text.</summary>
	public const ushort DescriptionOption = 3;

	/// <summary>The option that holds the unit of the interface's timestamps (if_tsresol), in one byte: a power of ten, or of two when the high bit is set.</summary>
	public const ushort TimestampResolutionOption = 9;

	/// <summary>The option that holds the seconds added to every timestamp of the interface (if_tsoffset), as a 64-bit number.</summary>
	public const ushort TimestampOffsetOption = 14;
}
