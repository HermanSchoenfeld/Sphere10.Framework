// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// The block that holds one packet and nothing about it but its length on the network. It belongs to the first interface of its section,
/// whose capture limit says how many of the packet's bytes the block holds.
/// </summary>
/// <param name="OriginalLength">The packet's length on the network.</param>
/// <param name="Data">The packet's bytes. A block that was read holds them with the zeros that follow them in the file, because the block
/// itself does not say where they end.</param>
public sealed record PcapngSimplePacketBlock(uint OriginalLength, byte[] Data)
	: PcapngBlock(PcapngBlockType.SimplePacket);
