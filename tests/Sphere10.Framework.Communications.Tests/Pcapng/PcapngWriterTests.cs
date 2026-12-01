// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PcapngWriterTests {
	[Test]
	public async Task WhatIsWrittenIsReadBackWithItsBytesInterfaceTimeDirectionAndComment() {
		// 57 bytes, so the block pads the packet; a time that needs the full 100-nanosecond resolution
		var data = Enumerable.Range(1, 57).Select(value => (byte)value).ToArray();
		var when = new DateTime(2026, 11, 26, 3, 43, 54, DateTimeKind.Utc).AddTicks(3335137);
		using var capture = new MemoryStream();
		await using (var writer = await PcapngWriter.CreateAsync(capture, "System Expert", false)) {
			var adapter = await writer.AddInterfaceAsync(1, "WiFi", "Packet Monitor component 16");
			await writer.WritePacketAsync(adapter, when, data, (uint)data.Length + 100, PcapngPacketDirection.Outbound, "Dropped: Reason 12");
			Assert.That(writer.Length, Is.EqualTo(capture.Length));
		}
		capture.Position = 0;
		var reader = new PcapngReader(capture);
		var packet = (await PcapngReaderTests.ReadAllAsync(reader)).Single();
		Assert.That(reader.End, Is.EqualTo(PcapngReadEnd.EndOfStream));
		Assert.That(reader.BytesRead, Is.EqualTo(capture.Length));
		Assert.That(packet.Data, Is.EqualTo(data));
		Assert.That(packet.TimestampUtc, Is.EqualTo(when));
		Assert.That(packet.Interface, Is.EqualTo(new PcapngInterface(1, 0, "WiFi", "Packet Monitor component 16", 7, 0)));
		Assert.That(packet.InterfaceId, Is.Zero);
		Assert.That(packet.Direction, Is.EqualTo(PcapngPacketDirection.Outbound));
		Assert.That(packet.OriginalLength, Is.EqualTo(data.Length + 100));
		Assert.That(packet.Comment, Is.EqualTo("Dropped: Reason 12"));
	}

	// Written out by hand from the PCAPNG specification, so that the writer is not only checked by the Framework's own reader: a section
	// header of version 1.0, an Ethernet interface named "en" whose timestamps count 10^-7 seconds, and a received 5-byte packet of which
	// 3 bytes were captured one second after the epoch, with the comment "hi".
	[Test]
	public async Task TheBytesAreTheBlocksThePcapngSpecificationDescribes() {
		var expected = (
			"0A0D0D0A" + "1C000000" + "4D3C2B1A" + "0100" + "0000" + "FFFFFFFFFFFFFFFF" + "1C000000"
			+ "01000000" + "28000000" + "0100" + "0000" + "00000000" + "02000200" + "656E0000" + "09000100" + "07000000" + "00000000" + "28000000"
			+ "06000000" + "38000000" + "00000000" + "00000000" + "80969800" + "03000000" + "05000000" + "AABBCC00" + "02000400" + "01000000" + "01000200" + "68690000" + "00000000" + "38000000"
		).ToHexByteArray();
		using var capture = new MemoryStream();
		await using (var writer = await PcapngWriter.CreateAsync(capture, ownsStream: false)) {
			var adapter = await writer.AddInterfaceAsync(1, "en");
			await writer.WritePacketAsync(adapter, DateTime.UnixEpoch.AddSeconds(1), new byte[] { 0xAA, 0xBB, 0xCC }, 5, PcapngPacketDirection.Inbound, "hi");
		}
		Assert.That(capture.ToArray().ToHexString(true), Is.EqualTo(expected.ToHexString(true)));
	}

	[Test]
	public async Task EachInterfaceKeepsItsOwnLinkTypeSoWirelessAndEthernetFramesShareAFile() {
		var ethernet = new byte[] { 1, 2, 3, 4, 5, 6 };
		var wireless = new byte[] { 9, 8, 7 };
		using var capture = new MemoryStream();
		await using (var writer = await PcapngWriter.CreateAsync(capture, ownsStream: false)) {
			var wired = await writer.AddInterfaceAsync(1, "Ethernet");
			var wifi = await writer.AddInterfaceAsync(105, "WiFi");
			Assert.That((wired, wifi, writer.InterfaceCount), Is.EqualTo((0U, 1U, 2U)));
			await writer.WritePacketAsync(wifi, DateTime.UnixEpoch.AddSeconds(2), wireless, (uint)wireless.Length, PcapngPacketDirection.Outbound);
			await writer.WritePacketAsync(wired, DateTime.UnixEpoch.AddSeconds(3), ethernet, (uint)ethernet.Length, PcapngPacketDirection.Inbound);
		}
		capture.Position = 0;
		var packets = await PcapngReaderTests.ReadAllAsync(new PcapngReader(capture));
		Assert.That(packets.Select(packet => packet.Interface.LinkType), Is.EqualTo(new ushort[] { 105, 1 }));
		Assert.That(packets.Select(packet => packet.InterfaceId), Is.EqualTo(new uint[] { 1, 0 }));
		Assert.That(packets.Select(packet => packet.Interface.Name), Is.EqualTo(new[] { "WiFi", "Ethernet" }));
		Assert.That(packets.Select(packet => packet.Direction), Is.EqualTo(new[] { PcapngPacketDirection.Outbound, PcapngPacketDirection.Inbound }));
		Assert.That(packets.Select(packet => packet.Data), Is.EqualTo(new[] { wireless, ethernet }));
		Assert.That(packets.Select(packet => packet.Comment), Is.All.Empty);
	}

	[Test]
	public async Task ABlockTakesExactlyTheBytesThatWereMeasured() {
		using var capture = new MemoryStream();
		await using var writer = await PcapngWriter.CreateAsync(capture, "System Expert", false);
		foreach (var name in new[] { null, "W", "WiFi", "Ethernet 2" })
			foreach (var description in new[] { null, "Packet Monitor component 16" }) {
				var before = writer.Length;
				await writer.AddInterfaceAsync(1, name, description);
				Assert.That(writer.Length - before, Is.EqualTo(writer.MeasureInterface(name, description)), $"interface '{name}', '{description}'");
			}
		foreach (var length in new[] { 0, 1, 2, 3, 4, 5, 1514 })
			foreach (var direction in new[] { PcapngPacketDirection.Unknown, PcapngPacketDirection.Inbound })
				foreach (var comment in new[] { null, "Dropped", "Dropped: Reason 12" }) {
					var before = writer.Length;
					await writer.WritePacketAsync(0, DateTime.UnixEpoch, new byte[length], (uint)length, direction, comment);
					Assert.That(writer.Length - before, Is.EqualTo(writer.MeasurePacket(new byte[length], direction, comment)), $"{length} bytes, {direction}, '{comment}'");
				}
		Assert.That(writer.Length, Is.EqualTo(capture.Length));

		// Everything measured is also what a reader finds: each block's length is a whole number of 32-bit words and the file reads to its end
		capture.Position = 0;
		var reader = new PcapngReader(capture);
		Assert.That(await PcapngReaderTests.ReadAllAsync(reader), Has.Length.EqualTo(7 * 2 * 3));
		Assert.That(reader.BytesRead, Is.EqualTo(capture.Length));
	}

	[Test]
	public async Task ASectionWithoutPacketsIsAWholeFile() {
		using var capture = new MemoryStream();
		await using (await PcapngWriter.CreateAsync(capture, ownsStream: false)) {
		}
		Assert.That(capture.Length, Is.EqualTo(28), "A section header without options.");
		capture.Position = 0;
		var reader = new PcapngReader(capture);
		Assert.That(await PcapngReaderTests.ReadAllAsync(reader), Is.Empty);
		Assert.That(reader.End, Is.EqualTo(PcapngReadEnd.EndOfStream));
	}

	[Test]
	public async Task APacketCannotNameAnInterfaceThatWasNotDescribed() {
		using var capture = new MemoryStream();
		await using var writer = await PcapngWriter.CreateAsync(capture, ownsStream: false);
		await Assert.ThatAsync(() => writer.WritePacketAsync(0, DateTime.UnixEpoch, new byte[4], 4), Throws.InstanceOf<ArgumentException>());
		await writer.AddInterfaceAsync(1);
		await writer.WritePacketAsync(0, DateTime.UnixEpoch, new byte[4], 4);
		await Assert.ThatAsync(() => writer.WritePacketAsync(1, DateTime.UnixEpoch, new byte[4], 4), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public async Task ATextLongerThanAnOptionHoldsIsCutToTheWholeCharactersThatFit() {
		// An option's length is 16 bits wide. Each of these letters takes two bytes in UTF-8, so 32,767 of them fit and one byte stays unused.
		var comment = new string('ä', 40000);
		using var capture = new MemoryStream();
		await using (var writer = await PcapngWriter.CreateAsync(capture, ownsStream: false)) {
			var adapter = await writer.AddInterfaceAsync(1);
			var before = writer.Length;
			await writer.WritePacketAsync(adapter, DateTime.UnixEpoch, new byte[] { 1 }, 1, comment: comment);
			Assert.That(writer.Length - before, Is.EqualTo(writer.MeasurePacket(new byte[] { 1 }, comment: comment)));
		}
		capture.Position = 0;
		var packet = (await PcapngReaderTests.ReadAllAsync(new PcapngReader(capture))).Single();
		Assert.That(packet.Comment, Is.EqualTo(new string('ä', 32767)));
		Assert.That(Encoding.UTF8.GetByteCount(packet.Comment), Is.LessThanOrEqualTo(ushort.MaxValue));
	}

	[Test]
	public async Task DisposingAWriterThatOwnsItsStreamClosesIt() {
		var capture = new MemoryStream();
		await using (await PcapngWriter.CreateAsync(capture)) {
		}
		Assert.That(capture.CanWrite, Is.False);
		await Assert.ThatAsync(() => PcapngWriter.CreateAsync(capture), Throws.InstanceOf<ArgumentException>(), "A stream that cannot be written is refused.");
	}
}
