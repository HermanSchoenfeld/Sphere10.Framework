// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// The block that holds one packet with the interface it was captured at, its time and its options. The captured length the file records
/// is the length of <paramref name="Data"/>.
/// </summary>
/// <param name="InterfaceId">The number, within the section, of the interface description the packet belongs to.</param>
/// <param name="Timestamp">When the packet was captured, counted in the unit and from the offset its interface records.</param>
/// <param name="Data">The captured bytes, without the zeros that follow them in the file.</param>
/// <param name="OriginalLength">The packet's length on the network, which is at least the length of <paramref name="Data"/>.</param>
/// <param name="Options">The packet's options, such as <see cref="FlagsOption"/> and <see cref="PcapngOption.Comment"/>, or empty for none.</param>
public sealed record PcapngEnhancedPacketBlock(uint InterfaceId, ulong Timestamp, byte[] Data, uint OriginalLength, PcapngOption[] Options)
	: PcapngBlock(PcapngBlockType.EnhancedPacket) {
	/// <summary>The option that holds the packet's flags (epb_flags), as a 32-bit number whose two lowest bits are a <see cref="PcapngPacketDirection"/>.</summary>
	public const ushort FlagsOption = 2;
}
