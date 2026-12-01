// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications;

/// <summary>
/// What a captured frame begins with, as pcap and PCAPNG number it (LINKTYPE_*). A PCAPNG interface description records one of these for
/// its packets, and <c>Tools.Network.DecodeFrame</c> decodes the ones named here. Another number can be cast to this type and is reported
/// as unsupported.
/// </summary>
public enum NetworkLinkType : ushort {
	/// <summary>An Ethernet header, possibly followed by VLAN tags (LINKTYPE_ETHERNET).</summary>
	Ethernet = 1,

	/// <summary>An IPv4 or IPv6 header, told apart by its version (LINKTYPE_RAW).</summary>
	RawIp = 101,

	/// <summary>An IEEE 802.11 wireless header (LINKTYPE_IEEE802_11).</summary>
	Ieee80211 = 105,

	/// <summary>An IPv4 header (LINKTYPE_IPV4).</summary>
	IPv4 = 228,

	/// <summary>An IPv6 header (LINKTYPE_IPV6).</summary>
	IPv6 = 229
}
