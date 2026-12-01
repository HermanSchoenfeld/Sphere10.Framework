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
/// Decodes the headers of a captured frame layer by layer into a <see cref="NetworkFrame"/>: the link layer, the IPv4 or IPv6 header and
/// the TCP or UDP header. It stops at the first layer it cannot read and says why. Nothing is reassembled or decrypted.
/// </summary>
/// <remarks>
/// A segment captured before the adapter splits it (large send offload) has an IP length of zero, and is read to the end of the frame. A
/// frame Windows has decrypted may still carry its 802.11 cipher header before the LLC/SNAP header, which is looked for after 0, 8 and 4
/// bytes. The public entry point is <c>Tools.Network.DecodeFrame</c>.
/// </remarks>
internal static class NetworkFrameDecoder {
	private const ushort IPv4EtherType = 0x0800;
	private const ushort IPv6EtherType = 0x86DD;
	private const ushort VlanEtherType = 0x8100;
	private const ushort ProviderVlanEtherType = 0x88A8;
	private const int HardwareAddressBytes = 6;
	private const int EthernetHeaderBytes = 14;
	private const int EthernetTypeOffset = 12;
	private const int VlanTagBytes = 4;
	private const int MaximumVlanTags = 2;
	private const int IPv4MinimumHeaderBytes = 20;
	private const int IPv6HeaderBytes = 40;
	private const int MaximumIPv6ExtensionHeaders = 8;
	private const int IPv6FragmentHeader = 44;
	private const ushort IPv4FragmentMask = 0x3FFF;
	private const int TcpMinimumHeaderBytes = 20;
	private const int UdpHeaderBytes = 8;
	private const int WirelessFrameControlBytes = 2;
	private const int WirelessHeaderBytes = 24;
	private const int WirelessFirstAddress = 4;
	private const int WirelessSecondAddress = 10;
	private const int WirelessThirdAddress = 16;
	private const int WirelessFourthAddress = 24;
	private const int WirelessQualityOfServiceBytes = 2;
	private const int WirelessHighThroughputControlBytes = 4;
	private const int SnapHeaderBytes = 8;
	private const int WirelessDataType = 2;
	private const byte WirelessVersionMask = 0x03;
	private const byte WirelessNoPayloadSubtype = 0x04;
	private const byte WirelessQualityOfServiceSubtype = 0x08;
	private const byte WirelessToDistributionFlag = 0x01;
	private const byte WirelessFromDistributionFlag = 0x02;
	private const byte WirelessProtectedFlag = 0x40;
	private const byte WirelessOrderFlag = 0x80;
	private const byte WirelessAggregateFlag = 0x80;

	// A frame Windows has decrypted may still carry its cipher header ahead of the LLC/SNAP header: 8 bytes for CCMP, GCMP and TKIP, 4 for WEP.
	private static readonly int[] NoCipherHeader = { 0 };
	private static readonly int[] CipherHeaders = { 0, 8, 4 };

	/// <summary>Decodes a frame that begins with a header of the given link type.</summary>
	public static NetworkFrame Decode(NetworkLinkType linkType, byte[] data) {
		// The link layer says where the network packet starts and what it is.
		Guard.ArgumentNotNull(data, nameof(data));
		var frame = linkType switch {
			NetworkLinkType.Ethernet => DecodeEthernet(data),
			NetworkLinkType.Ieee80211 => DecodeWireless(data),
			NetworkLinkType.RawIp or NetworkLinkType.IPv4 or NetworkLinkType.IPv6 => DecodeRawIp(data),
			_ => new NetworkFrame { Limit = NetworkFrameLimit.UnsupportedLinkType }
		} with { LinkType = linkType };
		if (frame.Limit != NetworkFrameLimit.None || frame.EtherType is not (IPv4EtherType or IPv6EtherType))
			return frame;

		// The IP header says where the transport header starts and which protocol it is.
		frame = frame.EtherType == IPv4EtherType ? DecodeIPv4(frame, data) : DecodeIPv6(frame, data);
		if (frame.Limit != NetworkFrameLimit.None || frame.IpProtocol is not (NetworkFrame.TcpProtocol or NetworkFrame.UdpProtocol))
			return frame;
		return DecodeTransport(frame, data);
	}

	// Reads the Ethernet header and up to two VLAN tags.
	private static NetworkFrame DecodeEthernet(byte[] data) {
		// The receiver comes first, then the sender, then the EtherType.
		if (data.Length < EthernetHeaderBytes)
			return new NetworkFrame { Limit = NetworkFrameLimit.TruncatedEthernetHeader };
		var frame = new NetworkFrame {
			DestinationHardwareAddress = data.AsSpan(0, HardwareAddressBytes).ToArray(),
			SourceHardwareAddress = data.AsSpan(HardwareAddressBytes, HardwareAddressBytes).ToArray()
		};
		var etherType = EndianBitConverter.Big.ToUInt16(data, EthernetTypeOffset);
		var offset = EthernetHeaderBytes;

		// A VLAN tag, or a provider tag above it, carries the EtherType of what follows it.
		for (var tag = 0; etherType is VlanEtherType or ProviderVlanEtherType && tag < MaximumVlanTags; tag++) {
			if (offset + VlanTagBytes > data.Length)
				return frame with { Limit = NetworkFrameLimit.TruncatedVlanHeader };
			etherType = EndianBitConverter.Big.ToUInt16(data, offset + 2);
			offset += VlanTagBytes;
		}
		return frame with { EtherType = etherType, NetworkOffset = offset };
	}

	// Reads an IEEE 802.11 data frame's addresses and the LLC/SNAP header that names the EtherType of its payload.
	private static NetworkFrame DecodeWireless(byte[] data) {
		// Only data frames of protocol version zero carry a network packet.
		if (data.Length < WirelessFrameControlBytes)
			return new NetworkFrame { Limit = NetworkFrameLimit.TruncatedWirelessHeader };
		if ((data[0] & WirelessVersionMask) != 0)
			return new NetworkFrame { Limit = NetworkFrameLimit.UnsupportedWirelessVersion };
		var type = (data[0] >> 2) & 3;
		var subtype = data[0] >> 4;
		var flags = data[1];
		if (type != WirelessDataType)
			return new NetworkFrame {
				Limit = type switch { 0 => NetworkFrameLimit.WirelessManagementFrame, 1 => NetworkFrameLimit.WirelessControlFrame, _ => NetworkFrameLimit.WirelessExtensionFrame }
			};

		// The header grows with a fourth address, a quality-of-service field and a high-throughput field.
		var toDistribution = (flags & WirelessToDistributionFlag) != 0;
		var fromDistribution = (flags & WirelessFromDistributionFlag) != 0;
		var qualityOfService = (subtype & WirelessQualityOfServiceSubtype) != 0;
		var qualityOfServiceOffset = WirelessHeaderBytes + (toDistribution && fromDistribution ? HardwareAddressBytes : 0);
		var highThroughput = (flags & WirelessOrderFlag) != 0 ? WirelessHighThroughputControlBytes : 0;
		var header = qualityOfServiceOffset + (qualityOfService ? WirelessQualityOfServiceBytes + highThroughput : 0);
		if (data.Length < header)
			return new NetworkFrame { Limit = NetworkFrameLimit.TruncatedWirelessHeader };

		// Which address is the sender and which the receiver depends on whether the frame goes to or comes from the access point.
		var source = fromDistribution ? toDistribution ? WirelessFourthAddress : WirelessThirdAddress : WirelessSecondAddress;
		var destination = toDistribution ? WirelessThirdAddress : WirelessFirstAddress;
		var frame = new NetworkFrame {
			SourceHardwareAddress = data.AsSpan(source, HardwareAddressBytes).ToArray(),
			DestinationHardwareAddress = data.AsSpan(destination, HardwareAddressBytes).ToArray()
		};
		if ((subtype & WirelessNoPayloadSubtype) != 0)
			return frame with { Limit = NetworkFrameLimit.WirelessFrameWithoutPayload };
		if (qualityOfService && (data[qualityOfServiceOffset] & WirelessAggregateFlag) != 0)
			return frame with { Limit = NetworkFrameLimit.AggregatedWirelessFrame };

		// The network packet follows an LLC/SNAP header, which names its EtherType.
		var protectedFrame = (flags & WirelessProtectedFlag) != 0;
		foreach (var cipherHeader in protectedFrame ? CipherHeaders : NoCipherHeader) {
			var snap = header + cipherHeader;
			if (data.Length >= snap + SnapHeaderBytes && data[snap] == 0xAA && data[snap + 1] == 0xAA && data[snap + 2] == 0x03)
				return frame with { EtherType = EndianBitConverter.Big.ToUInt16(data, snap + 6), NetworkOffset = snap + SnapHeaderBytes };
		}
		return frame with { Limit = protectedFrame ? NetworkFrameLimit.EncryptedWirelessFrame : NetworkFrameLimit.WirelessFrameWithoutSnapHeader };
	}

	// A raw IP frame is the IP packet itself, whose first four bits are its version.
	private static NetworkFrame DecodeRawIp(byte[] data)
		=> data.Length == 0
			? new NetworkFrame { Limit = NetworkFrameLimit.EmptyRawIpPacket }
			: new NetworkFrame { EtherType = (data[0] >> 4) == 4 ? IPv4EtherType : IPv6EtherType };

	// Reads an IPv4 header and refuses a fragment, whose transport header may be in another packet.
	private static NetworkFrame DecodeIPv4(NetworkFrame frame, byte[] data) {
		// The header is at least twenty bytes of version 4, and its lengths must fit each other and the frame.
		var offset = frame.NetworkOffset;
		if (offset + IPv4MinimumHeaderBytes > data.Length || data[offset] >> 4 != 4)
			return frame with { Limit = NetworkFrameLimit.InvalidIPv4Header };
		var header = (data[offset] & 15) * 4;
		int total = EndianBitConverter.Big.ToUInt16(data, offset + 2);

		// A segment the adapter is to split up itself (large send offload) is captured before that, with a total length of zero: it runs
		// to the end of the frame.
		if (total == 0)
			total = data.Length - offset;
		if (header < IPv4MinimumHeaderBytes || total < header || offset + header > data.Length)
			return frame with { Limit = NetworkFrameLimit.InvalidIPv4Lengths };
		if ((EndianBitConverter.Big.ToUInt16(data, offset + 6) & IPv4FragmentMask) != 0)
			return frame with { Limit = NetworkFrameLimit.FragmentedIPv4 };

		// What follows the header is the payload until a transport header is read.
		var transport = offset + header;
		var end = Math.Min(data.Length, offset + total);
		return frame with {
			SourceAddress = new IPAddress(data.AsSpan(offset + 12, 4)),
			DestinationAddress = new IPAddress(data.AsSpan(offset + 16, 4)),
			IpProtocol = data[offset + 9],
			TransportOffset = transport,
			PacketEnd = end,
			PayloadOffset = transport,
			PayloadBytes = Math.Max(0, end - transport)
		};
	}

	// Reads an IPv6 header and its extension headers, and refuses a fragment or a jumbogram.
	private static NetworkFrame DecodeIPv6(NetworkFrame frame, byte[] data) {
		// The header is forty bytes of version 6.
		var offset = frame.NetworkOffset;
		if (offset + IPv6HeaderBytes > data.Length || data[offset] >> 4 != 6)
			return frame with { Limit = NetworkFrameLimit.InvalidIPv6Header };
		var protocol = (int)data[offset + 6];
		var transport = offset + IPv6HeaderBytes;
		int payloadLength = EndianBitConverter.Big.ToUInt16(data, offset + 4);

		// A length of zero is a jumbogram when a hop-by-hop header follows, which holds the real length. Otherwise it is a segment the
		// adapter is to split up itself, which runs to the end of the frame.
		if (payloadLength == 0) {
			if (protocol == 0)
				return frame with { Limit = NetworkFrameLimit.IPv6Jumbogram };
			payloadLength = data.Length - transport;
		}
		var end = Math.Min(data.Length, transport + payloadLength);

		// Hop-by-hop, routing and destination options headers each name the next header and their own length in eight-byte units.
		var extensions = 0;
		while (protocol is 0 or 43 or 60) {
			if (++extensions > MaximumIPv6ExtensionHeaders || transport + 2 > end)
				return frame with { Limit = NetworkFrameLimit.InvalidIPv6ExtensionChain };
			var next = data[transport];
			transport += (data[transport + 1] + 1) * 8;
			protocol = next;
		}
		if (protocol == IPv6FragmentHeader)
			return frame with { Limit = NetworkFrameLimit.FragmentedIPv6 };

		// What follows the extension headers is the payload until a transport header is read.
		return frame with {
			SourceAddress = new IPAddress(data.AsSpan(offset + 8, 16)),
			DestinationAddress = new IPAddress(data.AsSpan(offset + 24, 16)),
			IpProtocol = protocol,
			TransportOffset = transport,
			PacketEnd = end,
			PayloadOffset = transport,
			PayloadBytes = Math.Max(0, end - transport)
		};
	}

	// Reads the ports of a TCP or UDP header, and the TCP fields.
	private static NetworkFrame DecodeTransport(NetworkFrame frame, byte[] data) {
		// The header's fixed part must lie within the packet before its ports are read.
		var tcp = frame.IpProtocol == NetworkFrame.TcpProtocol;
		var minimum = tcp ? TcpMinimumHeaderBytes : UdpHeaderBytes;
		var transport = frame.TransportOffset;
		var end = frame.PacketEnd;
		if (transport + minimum > end)
			return frame with { Limit = NetworkFrameLimit.TruncatedTransportHeader, PayloadOffset = 0, PayloadBytes = 0 };
		frame = frame with {
			SourcePort = EndianBitConverter.Big.ToUInt16(data, transport),
			DestinationPort = EndianBitConverter.Big.ToUInt16(data, transport + 2),
			PayloadOffset = 0,
			PayloadBytes = 0
		};

		// A TCP header names its own length, and a UDP header the length of the whole datagram.
		var headerLength = tcp ? (data[transport + 12] >> 4) * 4 : UdpHeaderBytes;
		if (headerLength < minimum || transport + headerLength > end)
			return frame with { Limit = NetworkFrameLimit.InvalidTransportHeaderLength };
		if (!tcp) {
			var datagramLength = EndianBitConverter.Big.ToUInt16(data, transport + 4);
			if (datagramLength < UdpHeaderBytes)
				return frame with { Limit = NetworkFrameLimit.InvalidUdpLength };
			end = Math.Min(end, transport + datagramLength);
		}

		// The payload follows the header, and a TCP header carries its sequence, acknowledgement and window.
		var payloadOffset = transport + headerLength;
		frame = frame with { PacketEnd = end, PayloadOffset = payloadOffset, PayloadBytes = Math.Max(0, end - payloadOffset) };
		if (!tcp)
			return frame;
		var flags = data[transport + 13];
		return frame with {
			TcpFlags = flags,
			TcpSequence = EndianBitConverter.Big.ToUInt32(data, transport + 4),
			TcpAcknowledgement = (flags & NetworkFrame.TcpAcknowledgementFlag) != 0 ? EndianBitConverter.Big.ToUInt32(data, transport + 8) : null,
			TcpWindow = EndianBitConverter.Big.ToUInt16(data, transport + 14)
		};
	}
}
