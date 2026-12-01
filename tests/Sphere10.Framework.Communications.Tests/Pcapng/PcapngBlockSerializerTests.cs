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
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>The block serializer against blocks written out by hand from the PCAPNG specification, in both byte orders, and against blocks
/// that are framed wrongly or hold damaged options.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class PcapngBlockSerializerTests {
	// An Ethernet interface named "en" whose timestamps count 10^-7 seconds, in little-endian and in big-endian byte order
	private const string InterfaceLittleEndian = "01000000" + "28000000" + "0100" + "0000" + "00000000" + "02000200" + "656E0000" + "09000100" + "07000000" + "00000000" + "28000000";
	private const string InterfaceBigEndian = "00000001" + "00000028" + "0001" + "0000" + "00000000" + "00020002" + "656E0000" + "00090001" + "07000000" + "00000000" + "00000028";

	// A received packet of the first interface: 3 of its 5 bytes at timestamp 0x0000000100000002, with its flags and the comment "hi"
	private const string PacketLittleEndian = "06000000" + "38000000" + "00000000" + "01000000" + "02000000" + "03000000" + "05000000" + "AABBCC00" + "02000400" + "01000000" + "01000200" + "68690000"
		+ "00000000" + "38000000";

	[TestCase(InterfaceLittleEndian, Endianness.LittleEndian, TestName = "AnInterfaceDescriptionIsItsFieldsAndItsOptions(little-endian)")]
	[TestCase(InterfaceBigEndian, Endianness.BigEndian, TestName = "AnInterfaceDescriptionIsItsFieldsAndItsOptions(big-endian)")]
	public void AnInterfaceDescriptionIsItsFieldsAndItsOptions(string bytes, Endianness endianness) {
		var serializer = new PcapngBlockSerializer();
		var block = (PcapngInterfaceDescriptionBlock)serializer.DeserializeBytes(bytes.ToHexByteArray(), endianness);
		Assert.That(block.Type, Is.EqualTo(PcapngBlockType.InterfaceDescription));
		Assert.That(block.LinkType, Is.EqualTo(1));
		Assert.That(block.SnapLength, Is.Zero);
		Assert.That(block.Options.Select(option => option.Code), Is.EqualTo(new[] { PcapngInterfaceDescriptionBlock.NameOption, PcapngInterfaceDescriptionBlock.TimestampResolutionOption }));
		Assert.That(block.Options[0].ToText(), Is.EqualTo("en"));
		Assert.That(block.Options[1].Value, Is.EqualTo(new byte[] { 7 }), "A value is held without the zeros that follow it.");

		// What was read is written back as the same bytes, of the size that was calculated
		Assert.That(serializer.SerializeToBytes(block, endianness).ToHexString(true), Is.EqualTo(bytes.ToHexByteArray().ToHexString(true)));
		Assert.That(serializer.CalculateSize(block), Is.EqualTo(bytes.Length / 2));
	}

	[Test]
	public void AnEnhancedPacketIsItsInterfaceTimeLengthsDataAndOptions() {
		var serializer = new PcapngBlockSerializer();
		var block = (PcapngEnhancedPacketBlock)serializer.DeserializeBytes(PacketLittleEndian.ToHexByteArray(), Endianness.LittleEndian);
		Assert.That(block.InterfaceId, Is.Zero);
		Assert.That(block.Timestamp, Is.EqualTo(0x0000000100000002UL), "The upper half of the time is written before the lower.");
		Assert.That(block.Data, Is.EqualTo(new byte[] { 0xAA, 0xBB, 0xCC }));
		Assert.That(block.OriginalLength, Is.EqualTo(5));
		Assert.That(block.Options.Select(option => option.Code), Is.EqualTo(new[] { PcapngEnhancedPacketBlock.FlagsOption, PcapngOption.Comment }));
		Assert.That(block.Options[0].Value, Is.EqualTo(new byte[] { 1, 0, 0, 0 }));
		Assert.That(block.Options[1].ToText(), Is.EqualTo("hi"));
		Assert.That(serializer.SerializeToBytes(block, Endianness.LittleEndian).ToHexString(true), Is.EqualTo(PacketLittleEndian.ToHexByteArray().ToHexString(true)));
	}

	[TestCase(Endianness.LittleEndian)]
	[TestCase(Endianness.BigEndian)]
	public void EveryKindOfBlockIsReadBackAsItWasWrittenAndTakesTheBytesThatWereCalculated(Endianness endianness) {
		var serializer = new PcapngBlockSerializer();
		var options = new[] { new PcapngOption(PcapngOption.Comment, new byte[] { 1, 2, 3, 4, 5 }), new PcapngOption(200, Array.Empty<byte>()) };
		var blocks = new PcapngBlock[] {
			new PcapngSectionHeaderBlock(1, 0, PcapngSectionHeaderBlock.UnspecifiedLength, Array.Empty<PcapngOption>()),
			new PcapngSectionHeaderBlock(1, 2, 4096, options),
			new PcapngInterfaceDescriptionBlock(105, 65535, options),
			new PcapngEnhancedPacketBlock(3, ulong.MaxValue - 1, new byte[] { 9, 8, 7, 6, 5, 4, 3 }, 1514, options),
			new PcapngEnhancedPacketBlock(0, 0, Array.Empty<byte>(), 0, Array.Empty<PcapngOption>()),
			new PcapngSimplePacketBlock(8, new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }),
			new PcapngOtherBlock((PcapngBlockType)0x0BAD, new byte[] { 0xDE, 0xAD, 0xBE, 0xEF })
		};
		foreach (var block in blocks) {
			var bytes = serializer.SerializeToBytes(block, endianness);
			Assert.That(bytes, Has.Length.EqualTo(serializer.CalculateSize(block)), $"{block.GetType().Name}: the calculated size");
			Assert.That(bytes.Length % 4, Is.Zero, $"{block.GetType().Name}: a whole number of 32-bit words");
			var read = serializer.DeserializeBytes(bytes, endianness);
			Assert.That(read.GetType(), Is.EqualTo(block.GetType()));
			Assert.That(serializer.SerializeToBytes(read, endianness), Is.EqualTo(bytes), $"{block.GetType().Name}: written back as it was read");
		}
	}

	[Test]
	public void ABlockWithoutOptionsWritesNoEndOfOptionsMarker() {
		var serializer = new PcapngBlockSerializer();
		var bytes = serializer.SerializeToBytes(new PcapngInterfaceDescriptionBlock(1, 0, Array.Empty<PcapngOption>()), Endianness.LittleEndian);
		Assert.That(bytes.ToHexString(true), Is.EqualTo(("01000000" + "14000000" + "0100" + "0000" + "00000000" + "14000000").ToHexByteArray().ToHexString(true)));
	}

	[Test]
	public void OptionsWithoutAnEndOfOptionsMarkerRunToTheEndOfTheBody() {
		// The interface "en" with nothing after its name option
		var bytes = ("01000000" + "1C000000" + "0100" + "0000" + "00000000" + "02000200" + "656E0000" + "1C000000").ToHexByteArray();
		var block = (PcapngInterfaceDescriptionBlock)new PcapngBlockSerializer().DeserializeBytes(bytes, Endianness.LittleEndian);
		Assert.That(block.Options.Single().ToText(), Is.EqualTo("en"));
	}

	[Test]
	public void AnOptionLongerThanItsBlockIsRefusedInAnInterfaceDescriptionAndEndsTheOptionsOfAPacket() {
		// Each block holds a whole option and then one that claims 64 bytes where 4 are left
		var serializer = new PcapngBlockSerializer();
		var interfaceDescription = ("01000000" + "24000000" + "0100" + "0000" + "00000000" + "02000200" + "656E0000" + "03004000" + "41424344" + "24000000").ToHexByteArray();
		var packet = ("06000000" + "34000000" + "00000000" + "00000000" + "00000000" + "03000000" + "05000000" + "AABBCC00" + "02000400" + "01000000" + "01004000" + "68690000" + "34000000").ToHexByteArray();
		Assert.That(() => serializer.DeserializeBytes(interfaceDescription, Endianness.LittleEndian), Throws.TypeOf<InvalidDataException>());
		var read = (PcapngEnhancedPacketBlock)serializer.DeserializeBytes(packet, Endianness.LittleEndian);
		Assert.That(read.Data, Is.EqualTo(new byte[] { 0xAA, 0xBB, 0xCC }));
		Assert.That(read.Options.Select(option => option.Code), Is.EqualTo(new[] { PcapngEnhancedPacketBlock.FlagsOption }), "The option before the damaged one is kept.");
	}

	[TestCase("01000000" + "14000000" + "0100" + "0000" + "00000000" + "15000000", TestName = "ABlockThatIsFramedWronglyIsRefused(length after the body differs)")]
	[TestCase("01000000" + "13000000" + "0100" + "0000" + "00000000" + "13000000", TestName = "ABlockThatIsFramedWronglyIsRefused(length not a multiple of four)")]
	[TestCase("01000000" + "08000000", TestName = "ABlockThatIsFramedWronglyIsRefused(length shorter than a block's frame)")]
	[TestCase("01000000" + "18000000" + "0100" + "0000" + "00000000" + "18000000", TestName = "ABlockThatIsFramedWronglyIsRefused(length beyond the stream)")]
	[TestCase("01000000" + "10000000" + "01000000" + "10000000", TestName = "ABlockThatIsFramedWronglyIsRefused(interface description without its capture limit)")]
	[TestCase("0A0D0D0A" + "1C000000" + "1A2B3C4D" + "0100" + "0000" + "FFFFFFFFFFFFFFFF" + "1C000000", TestName = "ABlockThatIsFramedWronglyIsRefused(section header read in the other byte order)")]
	public void ABlockThatIsFramedWronglyIsRefused(string bytes)
		=> Assert.That(() => new PcapngBlockSerializer().DeserializeBytes(bytes.ToHexByteArray(), Endianness.LittleEndian), Throws.TypeOf<InvalidDataException>());

	[Test]
	public void ASectionHeadersFirstBytesSayItsByteOrderAndEveryBlocksSayItsLength() {
		var littleEndian = ("0A0D0D0A" + "1C000000" + "4D3C2B1A").ToHexByteArray();
		var bigEndian = ("0A0D0D0A" + "0000001C" + "1A2B3C4D").ToHexByteArray();
		var interfaceDescription = ("01000000" + "14000000" + "01000000").ToHexByteArray();
		Assert.That(PcapngBlockSerializer.ReadSectionByteOrder(littleEndian), Is.SameAs(EndianBitConverter.Little));
		Assert.That(PcapngBlockSerializer.ReadSectionByteOrder(bigEndian), Is.SameAs(EndianBitConverter.Big));
		Assert.That(PcapngBlockSerializer.ReadSectionByteOrder(interfaceDescription), Is.Null, "Another block than a section header says nothing about the byte order.");
		Assert.That(() => PcapngBlockSerializer.ReadSectionByteOrder(("0A0D0D0A" + "1C000000" + "FFFFFFFF").ToHexByteArray()), Throws.TypeOf<InvalidDataException>());
		Assert.That(PcapngBlockSerializer.ReadTotalLength(littleEndian, EndianBitConverter.Little), Is.EqualTo(28));
		Assert.That(PcapngBlockSerializer.ReadTotalLength(bigEndian, EndianBitConverter.Big), Is.EqualTo(28));
		Assert.That(() => PcapngBlockSerializer.ReadTotalLength(new byte[8], EndianBitConverter.Little), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public void WhatTheFormatCannotHoldIsNotWritten() {
		var serializer = new PcapngBlockSerializer();
		var endOfOptions = new[] { new PcapngOption(PcapngOption.EndOfOptions, Array.Empty<byte>()) };
		var tooLong = new[] { new PcapngOption(PcapngOption.Comment, new byte[PcapngOption.MaximumValueBytes + 1]) };
		Assert.That(() => serializer.SerializeToBytes(new PcapngInterfaceDescriptionBlock(1, 0, endOfOptions), Endianness.LittleEndian), Throws.InstanceOf<ArgumentException>(),
			"The end-of-options marker is the serializer's to write.");
		Assert.That(() => serializer.SerializeToBytes(new PcapngInterfaceDescriptionBlock(1, 0, tooLong), Endianness.LittleEndian), Throws.InstanceOf<ArgumentException>());
		Assert.That(() => serializer.SerializeToBytes(new PcapngEnhancedPacketBlock(0, 0, new byte[8], 4, Array.Empty<PcapngOption>()), Endianness.LittleEndian),
			Throws.InstanceOf<ArgumentException>(), "More captured than the packet had.");
		Assert.That(() => serializer.SerializeToBytes(new PcapngOtherBlock((PcapngBlockType)0x0BAD, new byte[3]), Endianness.LittleEndian), Throws.InstanceOf<ArgumentException>(),
			"A body that is not a whole number of 32-bit words.");
	}
}
