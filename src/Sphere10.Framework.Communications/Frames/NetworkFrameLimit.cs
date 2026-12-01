// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// Where the decoding of a <see cref="NetworkFrame"/> stopped before its transport header, and why. A frame that is not IP, or whose IP
/// packet carries neither TCP nor UDP, was decoded as far as it goes and has no limit.
/// </summary>
public enum NetworkFrameLimit {
	/// <summary>The frame was decoded as far as the decoder goes.</summary>
	None,

	/// <summary>The frame's link type is not one the decoder knows.</summary>
	UnsupportedLinkType,

	/// <summary>The frame is shorter than an Ethernet header.</summary>
	TruncatedEthernetHeader,

	/// <summary>The frame ends inside a VLAN tag.</summary>
	TruncatedVlanHeader,

	/// <summary>The frame is shorter than its 802.11 header.</summary>
	TruncatedWirelessHeader,

	/// <summary>The 802.11 header names a protocol version other than zero.</summary>
	UnsupportedWirelessVersion,

	/// <summary>An 802.11 management frame, which carries no network packet.</summary>
	WirelessManagementFrame,

	/// <summary>An 802.11 control frame, which carries no network packet.</summary>
	WirelessControlFrame,

	/// <summary>An 802.11 extension frame, which carries no network packet.</summary>
	WirelessExtensionFrame,

	/// <summary>An 802.11 data frame of a subtype without a payload.</summary>
	WirelessFrameWithoutPayload,

	/// <summary>An 802.11 data frame that aggregates several packets (A-MSDU), which is not taken apart.</summary>
	AggregatedWirelessFrame,

	/// <summary>An encrypted 802.11 data frame.</summary>
	EncryptedWirelessFrame,

	/// <summary>An 802.11 data frame whose payload does not begin with an LLC/SNAP header.</summary>
	WirelessFrameWithoutSnapHeader,

	/// <summary>A raw IP frame without a byte.</summary>
	EmptyRawIpPacket,

	/// <summary>The IPv4 header is cut short or is not version 4.</summary>
	InvalidIPv4Header,

	/// <summary>The IPv4 header and total lengths contradict each other or the frame.</summary>
	InvalidIPv4Lengths,

	/// <summary>An IPv4 fragment, which needs reassembly before its transport header can be read.</summary>
	FragmentedIPv4,

	/// <summary>The IPv6 header is cut short or is not version 6.</summary>
	InvalidIPv6Header,

	/// <summary>An IPv6 jumbogram, whose length is in a hop-by-hop option.</summary>
	IPv6Jumbogram,

	/// <summary>The IPv6 extension headers run past the packet or number more than eight.</summary>
	InvalidIPv6ExtensionChain,

	/// <summary>An IPv6 fragment, which needs reassembly before its transport header can be read.</summary>
	FragmentedIPv6,

	/// <summary>The packet ends before the TCP or UDP header does.</summary>
	TruncatedTransportHeader,

	/// <summary>The TCP header names a length shorter than a TCP header or longer than the packet.</summary>
	InvalidTransportHeaderLength,

	/// <summary>The UDP header names a length shorter than a UDP header.</summary>
	InvalidUdpLength
}
