// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// What a PCAPNG block is, as the number its first four bytes hold. A file may hold blocks of other types than the ones named here;
/// <see cref="PcapngBlockSerializer"/> keeps those as a <see cref="PcapngOtherBlock"/>.
/// </summary>
public enum PcapngBlockType : uint {
	/// <summary>Describes a place packets were captured.</summary>
	InterfaceDescription = 1,

	/// <summary>A packet without a time or an interface of its own.</summary>
	SimplePacket = 3,

	/// <summary>A packet with its interface, its time and its options.</summary>
	EnhancedPacket = 6,

	/// <summary>Begins a section. The number reads the same in both byte orders.</summary>
	SectionHeader = 0x0A0D0D0A
}
