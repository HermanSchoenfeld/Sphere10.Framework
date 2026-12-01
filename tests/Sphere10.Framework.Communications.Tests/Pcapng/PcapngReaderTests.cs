// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>The reader against files written out by hand from the PCAPNG specification, so that it is not only checked by the Framework's
/// own writer, and against what a damaged or unfinished file holds.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PcapngReaderTests {
	// A section header of version 1.0 without options, an Ethernet interface without options, and that interface with a capture limit of four bytes
	private const string SectionHeader = "0A0D0D0A" + "1C000000" + "4D3C2B1A" + "0100" + "0000" + "FFFFFFFFFFFFFFFF" + "1C000000";
	private const string EthernetInterface = "01000000" + "14000000" + "0100" + "0000" + "00000000" + "14000000";
	private const string EthernetInterfaceLimitedToFourBytes = "01000000" + "14000000" + "0100" + "0000" + "04000000" + "14000000";

	// An enhanced packet block of the first interface: 3 of a packet's 5 bytes, at timestamp 1,000,000, without options
	private const string ThreeBytePacket = "06000000" + "24000000" + "00000000" + "00000000" + "40420F00" + "03000000" + "05000000" + "AABBCC00" + "24000000";

	[Test]
	public async Task APacketOfAnInterfaceWithoutOptionsHasTheFormatsDefaults() {
		var reader = new PcapngReader(Capture(SectionHeader, EthernetInterface, ThreeBytePacket));
		var packet = (await ReadAllAsync(reader)).Single();
		Assert.That(packet.Interface, Is.EqualTo(new PcapngInterface(1, 0, string.Empty, string.Empty, 6, 0)));
		Assert.That(packet.Data, Is.EqualTo(new byte[] { 0xAA, 0xBB, 0xCC }));
		Assert.That(packet.OriginalLength, Is.EqualTo(5));
		Assert.That(packet.TimestampUtc, Is.EqualTo(DateTime.UnixEpoch.AddSeconds(1)), "An interface that records no resolution counts microseconds.");
		Assert.That(packet.Direction, Is.EqualTo(PcapngPacketDirection.Unknown));
		Assert.That(packet.Comment, Is.Empty);
		Assert.That(reader.End, Is.EqualTo(PcapngReadEnd.EndOfStream));
		Assert.That(reader.BytesRead, Is.EqualTo(28 + 20 + 36));
	}

	[Test]
	public async Task ABigEndianSectionIsReadInItsOwnByteOrder() {
		var reader = new PcapngReader(Capture(
			"0A0D0D0A" + "0000001C" + "1A2B3C4D" + "0001" + "0000" + "FFFFFFFFFFFFFFFF" + "0000001C",
			"00000001" + "00000014" + "0069" + "0000" + "00000000" + "00000014",
			"00000006" + "00000024" + "00000000" + "00000000" + "000F4240" + "00000003" + "00000005" + "AABBCC00" + "00000024"));
		var packet = (await ReadAllAsync(reader)).Single();
		Assert.That(packet.Interface.LinkType, Is.EqualTo(105));
		Assert.That(packet.Data, Is.EqualTo(new byte[] { 0xAA, 0xBB, 0xCC }));
		Assert.That(packet.OriginalLength, Is.EqualTo(5));
		Assert.That(packet.TimestampUtc, Is.EqualTo(DateTime.UnixEpoch.AddSeconds(1)));
	}

	[Test]
	public async Task AnInterfacesResolutionAndOffsetGiveItsPacketsTheirTime() {
		// Timestamps in milliseconds (if_tsresol 3), ten seconds after the epoch (if_tsoffset 10): 1,500 is 11.5 seconds after it
		var reader = new PcapngReader(Capture(SectionHeader,
			"01000000" + "2C000000" + "0100" + "0000" + "00000000" + "09000100" + "03000000" + "0E000800" + "0A00000000000000" + "00000000" + "2C000000",
			"06000000" + "24000000" + "00000000" + "00000000" + "DC050000" + "03000000" + "05000000" + "AABBCC00" + "24000000"));
		var packet = (await ReadAllAsync(reader)).Single();
		Assert.That(packet.Interface.TimestampResolution, Is.EqualTo(3));
		Assert.That(packet.Interface.TimestampOffsetSeconds, Is.EqualTo(10));
		Assert.That(packet.TimestampUtc, Is.EqualTo(DateTime.UnixEpoch.AddSeconds(11.5)));
	}

	[Test]
	public async Task ASimplePacketBlockBelongsToTheFirstInterfaceAndHoldsWhatItsCaptureLimitAllows() {
		// A 9-byte packet of an interface that captures 4 bytes of each: the block holds those 4, and no time
		var reader = new PcapngReader(Capture(SectionHeader, EthernetInterfaceLimitedToFourBytes, "03000000" + "14000000" + "09000000" + "01020304" + "14000000"));
		var packet = (await ReadAllAsync(reader)).Single();
		Assert.That(packet.Data, Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
		Assert.That(packet.OriginalLength, Is.EqualTo(9));
		Assert.That(packet.TimestampUtc, Is.Null);
		Assert.That(packet.InterfaceId, Is.Zero);
		Assert.That(packet.Interface.SnapLength, Is.EqualTo(4));
	}

	[Test]
	public async Task SectionsOneAfterAnotherAreReadAsOneCaptureEachWithItsOwnInterfaces() {
		using var capture = new MemoryStream();
		foreach (var (linkType, name) in new[] { ((ushort)1, "Ethernet"), ((ushort)105, "WiFi") })
			await using (var writer = await PcapngWriter.CreateAsync(capture, ownsStream: false)) {
				var adapter = await writer.AddInterfaceAsync(linkType, name);
				await writer.WritePacketAsync(adapter, DateTime.UnixEpoch, new byte[] { (byte)linkType }, 1);
			}
		capture.Position = 0;
		var packets = await ReadAllAsync(new PcapngReader(capture));
		Assert.That(packets.Select(packet => packet.Interface.Name), Is.EqualTo(new[] { "Ethernet", "WiFi" }));
		Assert.That(packets.Select(packet => packet.Interface.LinkType), Is.EqualTo(new ushort[] { 1, 105 }));
		Assert.That(packets.Select(packet => packet.InterfaceId), Is.All.Zero, "Each section numbers its interfaces from zero.");
	}

	[Test]
	public async Task ABlockOfAnotherKindIsPassedOver() {
		var reader = new PcapngReader(Capture(SectionHeader, EthernetInterface, "AD0B0000" + "10000000" + "DEADBEEF" + "10000000", ThreeBytePacket));
		Assert.That(await ReadAllAsync(reader), Has.Length.EqualTo(1));
		Assert.That(reader.BytesRead, Is.EqualTo(28 + 20 + 16 + 36));
	}

	[Test]
	public async Task AStreamThatEndsInsideABlockEndsTheReadAfterItsLastWholePacket() {
		var whole = Capture(SectionHeader, EthernetInterface, ThreeBytePacket, ThreeBytePacket).ToArray();
		var reader = new PcapngReader(new MemoryStream(whole, 0, whole.Length - 10));
		Assert.That(await ReadAllAsync(reader), Has.Length.EqualTo(1), "The packet whose block is whole is read.");
		Assert.That(reader.End, Is.EqualTo(PcapngReadEnd.CutShort));
		Assert.That(reader.BytesRead, Is.EqualTo(28 + 20 + 36), "Only whole blocks count as read.");
	}

	[Test]
	public async Task TheReadStopsBeforeTheBlockThatWouldGoBeyondItsByteLimit() {
		// The section header and the interface fit the limit; the first packet block would go beyond it
		var reader = new PcapngReader(Capture(SectionHeader, EthernetInterface, ThreeBytePacket, ThreeBytePacket), 28 + 20 + 35);
		Assert.That(await ReadAllAsync(reader), Is.Empty);
		Assert.That(reader.End, Is.EqualTo(PcapngReadEnd.ByteLimit));
		Assert.That(reader.BytesRead, Is.EqualTo(28 + 20));

		// One byte more admits the first packet and not the second
		reader = new PcapngReader(Capture(SectionHeader, EthernetInterface, ThreeBytePacket, ThreeBytePacket), 28 + 20 + 36);
		Assert.That(await ReadAllAsync(reader), Has.Length.EqualTo(1));
		Assert.That(reader.End, Is.EqualTo(PcapngReadEnd.ByteLimit));
	}

	[TestCase("0A0D0D0A" + "1C000000" + "FFFFFFFF" + "0100" + "0000" + "FFFFFFFFFFFFFFFF" + "1C000000", "", TestName = "ABlockThatContradictsTheFormatIsRefused(byte-order magic)")]
	[TestCase("01000000" + "14000000" + "0100" + "0000" + "00000000" + "14000000", "", TestName = "ABlockThatContradictsTheFormatIsRefused(no section header)")]
	[TestCase(SectionHeader, "01000000" + "14000000" + "0100" + "0000" + "00000000" + "15000000", TestName = "ABlockThatContradictsTheFormatIsRefused(length trailer)")]
	[TestCase(SectionHeader, "01000000" + "13000000" + "0100" + "0000" + "00000000" + "13000000", TestName = "ABlockThatContradictsTheFormatIsRefused(length not a multiple of four)")]
	[TestCase(SectionHeader, "06000000" + "24000000" + "00000000" + "00000000" + "40420F00" + "03000000" + "05000000" + "AABBCC00" + "24000000",
		TestName = "ABlockThatContradictsTheFormatIsRefused(packet of an interface that was not described)")]
	[TestCase(SectionHeader + EthernetInterface, "06000000" + "24000000" + "00000000" + "00000000" + "40420F00" + "09000000" + "05000000" + "AABBCC00" + "24000000",
		TestName = "ABlockThatContradictsTheFormatIsRefused(more captured than the block holds)")]
	public async Task ABlockThatContradictsTheFormatIsRefused(string first, string second) {
		var reader = new PcapngReader(Capture(first, second));
		await Assert.ThatAsync(() => ReadAllAsync(reader), Throws.TypeOf<InvalidDataException>());
	}

	[Test]
	public void AReaderNeedsAStreamItCanReadAndALimitThatIsNotNegative() {
		Assert.That(() => new PcapngReader(null), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => new PcapngReader(new MemoryStream(), -1), Throws.InstanceOf<ArgumentException>());
		var closed = new MemoryStream();
		closed.Dispose();
		Assert.That(() => new PcapngReader(closed), Throws.InstanceOf<ArgumentException>());
	}

	internal static async Task<PcapngPacket[]> ReadAllAsync(PcapngReader reader) {
		var packets = new List<PcapngPacket>();
		await foreach (var packet in reader.ReadPacketsAsync())
			packets.Add(packet);
		return packets.ToArray();
	}

	private static MemoryStream Capture(params string[] blocks) => new(string.Concat(blocks).ToHexByteArray());
}
