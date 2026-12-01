// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>A place packets were captured, as an interface description block of a PCAPNG section records it.</summary>
/// <param name="LinkType">What each of the interface's packets begins with, as a PCAPNG link type (1 Ethernet, 105 IEEE 802.11, 101 raw IP).</param>
/// <param name="SnapLength">The most bytes captured of each packet, or zero for no limit.</param>
/// <param name="Name">The interface's name (if_name), such as the adapter's, or empty when the file records none.</param>
/// <param name="Description">A longer description of the interface (if_description), or empty when the file records none.</param>
/// <param name="TimestampResolution">The unit of the interface's timestamps (if_tsresol): a power of ten, or of two when the high bit is set.</param>
/// <param name="TimestampOffsetSeconds">The seconds added to every timestamp of the interface (if_tsoffset).</param>
public sealed record PcapngInterface(ushort LinkType, uint SnapLength, string Name, string Description, byte TimestampResolution, long TimestampOffsetSeconds);
