// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications;

/// <summary>One packet of a PCAPNG file, as its enhanced or simple packet block records it. The bytes are not decoded.</summary>
/// <param name="InterfaceId">The number of the interface within its section. A simple packet block always names the first.</param>
/// <param name="Interface">Where the packet was captured, which says what <paramref name="Data"/> begins with.</param>
/// <param name="TimestampUtc">When the packet was captured, in UTC. Null for a simple packet block, which records no time, and for a time
/// beyond what a <see cref="DateTime"/> holds.</param>
/// <param name="Data">The captured bytes, without the block's padding.</param>
/// <param name="OriginalLength">The packet's length on the network, which is larger than <paramref name="Data"/> when the capture cut it short.</param>
/// <param name="Direction">Which way the packet travelled, when the block's flags say.</param>
/// <param name="Comment">The block's comment, or empty when it has none.</param>
public sealed record PcapngPacket(uint InterfaceId, PcapngInterface Interface, DateTime? TimestampUtc, byte[] Data, uint OriginalLength, PcapngPacketDirection Direction, string Comment);
