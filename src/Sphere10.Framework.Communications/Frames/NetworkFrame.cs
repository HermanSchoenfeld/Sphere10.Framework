// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Net;

namespace Sphere10.Framework.Communications;

/// <summary>
/// The headers of one captured frame, as <c>Tools.Network.DecodeFrame</c> reads them: the link layer (Ethernet with its VLAN tags, or
/// IEEE 802.11), the IPv4 or IPv6 header, and the TCP or UDP header. Each layer is filled once the decoder has read it, and
/// <see cref="Limit"/> says where it stopped. Offsets count bytes from the start of the frame.
/// </summary>
public sealed record NetworkFrame {
	/// <summary>The IP protocol number of TCP.</summary>
	public const int TcpProtocol = 6;

	/// <summary>The IP protocol number of UDP.</summary>
	public const int UdpProtocol = 17;

	/// <summary>The TCP flag that says the acknowledgement number is set.</summary>
	public const byte TcpAcknowledgementFlag = 0x10;

	/// <summary>What the frame begins with.</summary>
	public NetworkLinkType LinkType { get; init; }

	/// <summary>Where decoding stopped before the transport header, or <see cref="NetworkFrameLimit.None"/>.</summary>
	public NetworkFrameLimit Limit { get; init; }

	/// <summary>The sender's hardware (MAC) address from the link header. Empty for raw IP and before the link header was read.</summary>
	public byte[] SourceHardwareAddress { get; init; } = Array.Empty<byte>();

	/// <summary>The receiver's hardware (MAC) address from the link header. Empty for raw IP and before the link header was read.</summary>
	public byte[] DestinationHardwareAddress { get; init; } = Array.Empty<byte>();

	/// <summary>The EtherType of the network packet, after any VLAN tags or the LLC/SNAP header. For raw IP it follows from the IP version.</summary>
	public ushort? EtherType { get; init; }

	/// <summary>Where the network packet starts.</summary>
	public int NetworkOffset { get; init; }

	/// <summary>The sender's IP address. Null unless the IP header was read whole.</summary>
	public IPAddress SourceAddress { get; init; }

	/// <summary>The receiver's IP address. Null unless the IP header was read whole.</summary>
	public IPAddress DestinationAddress { get; init; }

	/// <summary>The protocol the IP packet carries, after any IPv6 extension headers, such as <see cref="TcpProtocol"/>.</summary>
	public int? IpProtocol { get; init; }

	/// <summary>Where the transport header starts.</summary>
	public int TransportOffset { get; init; }

	/// <summary>Where the IP packet, or the UDP datagram, ends within the frame.</summary>
	public int PacketEnd { get; init; }

	/// <summary>The TCP or UDP source port.</summary>
	public ushort? SourcePort { get; init; }

	/// <summary>The TCP or UDP destination port.</summary>
	public ushort? DestinationPort { get; init; }

	/// <summary>The TCP flags byte.</summary>
	public byte? TcpFlags { get; init; }

	/// <summary>The TCP sequence number.</summary>
	public uint? TcpSequence { get; init; }

	/// <summary>The TCP acknowledgement number, when the flags say it is set.</summary>
	public uint? TcpAcknowledgement { get; init; }

	/// <summary>The TCP receive window.</summary>
	public ushort? TcpWindow { get; init; }

	/// <summary>Where the payload starts: after the transport header, or after the IP header when the packet carries neither TCP nor UDP.</summary>
	public int PayloadOffset { get; init; }

	/// <summary>How many payload bytes the frame holds.</summary>
	public int PayloadBytes { get; init; }

	/// <summary>Whether the IP header was read whole, so the frame has its addresses.</summary>
	public bool IsIp => SourceAddress != null;
}
