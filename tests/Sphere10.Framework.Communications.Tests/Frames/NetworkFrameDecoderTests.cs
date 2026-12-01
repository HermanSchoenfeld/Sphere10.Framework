// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Net;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>Frame decoding against frames written out by hand from the Ethernet, IEEE 802.11, IPv4, IPv6, TCP and UDP header layouts.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class NetworkFrameDecoderTests {
	// Ethernet from 02:00:00:00:00:01 to 02:00:00:00:00:02
	private const string EthernetHeader = "020000000002" + "020000000001";

	// IPv4 from 192.168.0.1 to 192.168.0.2 carrying 20 bytes of TCP, and that TCP header: port 1234 to 80, sequence 1, acknowledgement 2,
	// SYN and ACK, window 1024
	private const string IPv4WithTcp = "4500" + "0028" + "0000" + "4000" + "40" + "06" + "0000" + "C0A80001" + "C0A80002";
	private const string TcpSynAck = "04D2" + "0050" + "00000001" + "00000002" + "50" + "12" + "0400" + "0000" + "0000";

	[Test]
	public void AnEthernetFrameIsReadDownToItsTcpHeader() {
		var frame = Decode(NetworkLinkType.Ethernet, EthernetHeader + "0800" + IPv4WithTcp + TcpSynAck);
		Assert.That(frame.Limit, Is.EqualTo(NetworkFrameLimit.None));
		Assert.That(frame.SourceHardwareAddress, Is.EqualTo("020000000001".ToHexByteArray()));
		Assert.That(frame.DestinationHardwareAddress, Is.EqualTo("020000000002".ToHexByteArray()));
		Assert.That((frame.EtherType, frame.NetworkOffset), Is.EqualTo(((ushort?)0x0800, 14)));
		Assert.That((frame.SourceAddress, frame.DestinationAddress), Is.EqualTo((IPAddress.Parse("192.168.0.1"), IPAddress.Parse("192.168.0.2"))));
		Assert.That((frame.IpProtocol, frame.TransportOffset, frame.PacketEnd), Is.EqualTo(((int?)NetworkFrame.TcpProtocol, 34, 54)));
		Assert.That((frame.SourcePort, frame.DestinationPort), Is.EqualTo(((ushort?)1234, (ushort?)80)));
		Assert.That((frame.TcpFlags, frame.TcpSequence, frame.TcpAcknowledgement, frame.TcpWindow), Is.EqualTo(((byte?)0x12, (uint?)1, (uint?)2, (ushort?)1024)));
		Assert.That((frame.PayloadOffset, frame.PayloadBytes), Is.EqualTo((54, 0)));
	}

	[Test]
	public void AVlanTagIsPassedOverAndAFrameCutInsideItStopsThere() {
		Assert.That(Decode(NetworkLinkType.Ethernet, EthernetHeader + "8100" + "0001" + "0800" + IPv4WithTcp + TcpSynAck).NetworkOffset, Is.EqualTo(18));
		var cut = Decode(NetworkLinkType.Ethernet, EthernetHeader + "8100" + "00");
		Assert.That(cut.Limit, Is.EqualTo(NetworkFrameLimit.TruncatedVlanHeader));
		Assert.That(cut.SourceHardwareAddress, Has.Length.EqualTo(6), "The addresses before the tag were read.");
		Assert.That(Decode(NetworkLinkType.Ethernet, "0200000000").Limit, Is.EqualTo(NetworkFrameLimit.TruncatedEthernetHeader));
	}

	[Test]
	public void AnIPv6UdpDatagramIsReadPastAHopByHopHeaderToItsOwnLength() {
		// IPv6 from ::1 to ::2 with a hop-by-hop header of eight bytes before a UDP datagram of 12 bytes, 4 of them payload, and 2 bytes after it
		var frame = Decode(NetworkLinkType.RawIp,
			"60000000" + "0016" + "00" + "40" + "00000000000000000000000000000001" + "00000000000000000000000000000002"
			+ "11" + "00" + "000000000000" + "0035" + "D431" + "000C" + "0000" + "DEADBEEF" + "FFFF");
		Assert.That(frame.Limit, Is.EqualTo(NetworkFrameLimit.None));
		Assert.That(frame.EtherType, Is.EqualTo((ushort)0x86DD), "A raw IP frame takes its EtherType from its version.");
		Assert.That((frame.SourceAddress, frame.DestinationAddress), Is.EqualTo((IPAddress.Parse("::1"), IPAddress.Parse("::2"))));
		Assert.That((frame.IpProtocol, frame.TransportOffset), Is.EqualTo(((int?)NetworkFrame.UdpProtocol, 48)));
		Assert.That((frame.SourcePort, frame.DestinationPort), Is.EqualTo(((ushort?)53, (ushort?)54321)));
		Assert.That((frame.PayloadOffset, frame.PayloadBytes, frame.PacketEnd), Is.EqualTo((56, 4, 60)), "The datagram ends where its own length says.");
		Assert.That(frame.TcpFlags, Is.Null);
	}

	[Test]
	public void ASegmentCapturedBeforeTheAdapterSplitsItRunsToTheEndOfTheFrame() {
		// IPv4 total length zero, as large send offload leaves it, with 6 payload bytes after the TCP header
		var frame = Decode(NetworkLinkType.IPv4, "4500" + "0000" + "0000" + "4000" + "40" + "06" + "0000" + "C0A80001" + "C0A80002" + TcpSynAck + "010203040506");
		Assert.That((frame.Limit, frame.PacketEnd, frame.PayloadBytes), Is.EqualTo((NetworkFrameLimit.None, 46, 6)));
	}

	[Test]
	public void TrafficThatIsNeitherTcpNorUdpIsIpWithItsPayloadAfterTheIpHeader() {
		// An ICMP echo request of 8 bytes
		var frame = Decode(NetworkLinkType.RawIp, "4500" + "001C" + "0000" + "0000" + "40" + "01" + "0000" + "C0A80001" + "C0A80002" + "0800F7FF00000000");
		Assert.That((frame.Limit, frame.IsIp, frame.IpProtocol), Is.EqualTo((NetworkFrameLimit.None, true, (int?)1)));
		Assert.That((frame.PayloadOffset, frame.PayloadBytes), Is.EqualTo((20, 8)));
		Assert.That(frame.SourcePort, Is.Null);
	}

	[Test]
	public void AFrameThatIsNotIpHasItsEtherTypeAndNoLimit() {
		var frame = Decode(NetworkLinkType.Ethernet, EthernetHeader + "0806" + "0001080006040001");
		Assert.That((frame.Limit, frame.IsIp, frame.EtherType), Is.EqualTo((NetworkFrameLimit.None, false, (ushort?)0x0806)));
	}

	[TestCase("4500" + "0028" + "0000" + "2000" + "40" + "06" + "0000" + "C0A80001" + "C0A80002" + TcpSynAck, NetworkFrameLimit.FragmentedIPv4, TestName = "WhereDecodingStopsIsSaid(IPv4 fragment)")]
	[TestCase("4500" + "0028", NetworkFrameLimit.InvalidIPv4Header, TestName = "WhereDecodingStopsIsSaid(IPv4 header cut short)")]
	[TestCase("4300" + "0028" + "0000" + "4000" + "40" + "06" + "0000" + "C0A80001" + "C0A80002" + TcpSynAck, NetworkFrameLimit.InvalidIPv4Lengths, TestName = "WhereDecodingStopsIsSaid(IPv4 header length below 20)")]
	[TestCase("4500" + "0018" + "0000" + "4000" + "40" + "06" + "0000" + "C0A80001" + "C0A80002" + "04D20050", NetworkFrameLimit.TruncatedTransportHeader, TestName = "WhereDecodingStopsIsSaid(TCP header cut short)")]
	[TestCase("4500" + "0028" + "0000" + "4000" + "40" + "06" + "0000" + "C0A80001" + "C0A80002" + "04D20050" + "00000001" + "00000002" + "30" + "12" + "0400" + "0000" + "0000", NetworkFrameLimit.InvalidTransportHeaderLength, TestName = "WhereDecodingStopsIsSaid(TCP header length below 20)")]
	[TestCase("4500" + "001C" + "0000" + "4000" + "40" + "11" + "0000" + "C0A80001" + "C0A80002" + "0035" + "D431" + "0004" + "0000", NetworkFrameLimit.InvalidUdpLength, TestName = "WhereDecodingStopsIsSaid(UDP length below 8)")]
	[TestCase("60000000" + "0000" + "00" + "40" + "00000000000000000000000000000001" + "00000000000000000000000000000002", NetworkFrameLimit.IPv6Jumbogram, TestName = "WhereDecodingStopsIsSaid(IPv6 jumbogram)")]
	[TestCase("60000000" + "0008" + "2C" + "40" + "00000000000000000000000000000001" + "00000000000000000000000000000002" + "1100000100000001", NetworkFrameLimit.FragmentedIPv6, TestName = "WhereDecodingStopsIsSaid(IPv6 fragment)")]
	[TestCase("", NetworkFrameLimit.EmptyRawIpPacket, TestName = "WhereDecodingStopsIsSaid(empty raw IP)")]
	public void WhereDecodingStopsIsSaid(string rawIp, NetworkFrameLimit limit) {
		var frame = Decode(NetworkLinkType.RawIp, rawIp);
		Assert.That(frame.Limit, Is.EqualTo(limit));
		Assert.That(frame.IsIp, Is.EqualTo(limit is NetworkFrameLimit.TruncatedTransportHeader or NetworkFrameLimit.InvalidTransportHeaderLength or NetworkFrameLimit.InvalidUdpLength),
			"Only a frame whose IP header was read whole has its addresses.");
	}

	[Test]
	public void AWirelessDataFrameToTheAccessPointNamesItsSenderAndReceiverAndCarriesItsPacketAfterTheSnapHeader() {
		// A data frame to the access point: address 1 is the access point, address 2 the sender and address 3 the receiver
		var frame = Decode(NetworkLinkType.Ieee80211, "0801" + "0000" + "0A0000000001" + "020000000001" + "020000000002" + "0000"
			+ "AAAA03000000" + "0800" + IPv4WithTcp + TcpSynAck);
		Assert.That(frame.Limit, Is.EqualTo(NetworkFrameLimit.None));
		Assert.That(frame.SourceHardwareAddress, Is.EqualTo("020000000001".ToHexByteArray()));
		Assert.That(frame.DestinationHardwareAddress, Is.EqualTo("020000000002".ToHexByteArray()));
		Assert.That((frame.EtherType, frame.NetworkOffset, frame.SourcePort), Is.EqualTo(((ushort?)0x0800, 32, (ushort?)1234)));
	}

	[TestCase("8000" + "0000", NetworkFrameLimit.WirelessManagementFrame, TestName = "AWirelessFrameWithoutAPacketSaysWhy(management)")]
	[TestCase("D400" + "0000", NetworkFrameLimit.WirelessControlFrame, TestName = "AWirelessFrameWithoutAPacketSaysWhy(control)")]
	[TestCase("0900", NetworkFrameLimit.UnsupportedWirelessVersion, TestName = "AWirelessFrameWithoutAPacketSaysWhy(version 1)")]
	[TestCase("08", NetworkFrameLimit.TruncatedWirelessHeader, TestName = "AWirelessFrameWithoutAPacketSaysWhy(cut short)")]
	[TestCase("4801" + "0000" + "0A0000000001" + "020000000001" + "020000000002" + "0000", NetworkFrameLimit.WirelessFrameWithoutPayload, TestName = "AWirelessFrameWithoutAPacketSaysWhy(null data)")]
	[TestCase("0841" + "0000" + "0A0000000001" + "020000000001" + "020000000002" + "0000" + "0102030405060708090A", NetworkFrameLimit.EncryptedWirelessFrame, TestName = "AWirelessFrameWithoutAPacketSaysWhy(encrypted)")]
	public void AWirelessFrameWithoutAPacketSaysWhy(string bytes, NetworkFrameLimit limit) {
		var frame = Decode(NetworkLinkType.Ieee80211, bytes);
		Assert.That(frame.Limit, Is.EqualTo(limit));
		Assert.That(frame.EtherType, Is.Null);
	}

	[Test]
	public void ALinkTypeTheDecoderDoesNotKnowIsSaidToBeUnsupported() {
		var frame = Decode((NetworkLinkType)999, "00");
		Assert.That((frame.Limit, (ushort)frame.LinkType), Is.EqualTo((NetworkFrameLimit.UnsupportedLinkType, (ushort)999)));
	}

	private static NetworkFrame Decode(NetworkLinkType linkType, string hex) => Tools.Network.DecodeFrame(linkType, hex.ToHexByteArray());
}
