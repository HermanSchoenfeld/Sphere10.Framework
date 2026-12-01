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
using Sphere10.Framework.Windows.Bluetooth;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>Service records as devices send them, written out byte by byte from the SDP specification, read and written back.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class BluetoothServiceRecordSerializerTests {
	// An Audio Sink record: handle 0x00010001, class 0x110B, L2CAP PSM 25 then AVDTP 1.3, English in UTF-8 at 0x0100, and its name.
	private const string AudioSinkRecord = "3542" + "090000" + "0A00010001" + "090001" + "3503" + "19110B" + "090004" + "3510" + "3506" + "190100" + "090019"
		+ "3506" + "190019" + "090103" + "090006" + "3509" + "09656E" + "09006A" + "090100" + "090100" + "250A" + "417564696F2053696E6B";

	// A Hands-Free record: classes 0x111E and 0x1203, L2CAP without a PSM then RFCOMM channel 1, and no name.
	private const string HandsFreeRecord = "351C" + "090001" + "3506" + "19111E" + "191203" + "090004" + "350C" + "3503" + "190100" + "3505" + "190003" + "0801";

	[Test]
	public void ARecordIsReadAsTheDeviceSentItAndWrittenBackUnchanged() {
		// Every attribute every record has is read from the wire bytes
		var bytes = AudioSinkRecord.ToHexByteArray();
		var record = BluetoothServiceRecordSerializer.Instance.DeserializeBytes(bytes, Endianness.BigEndian);
		Assert.That(record.Attributes.Select(attribute => attribute.Id), Is.EqualTo(new ushort[] { 0x0000, 0x0001, 0x0004, 0x0006, 0x0100 }));
		Assert.That(record.Handle, Is.EqualTo(0x00010001U));
		Assert.That(record.ServiceClasses, Is.EqualTo(new[] { BluetoothUuids.FromShort(0x110B) }));
		Assert.That(record.ServiceName, Is.EqualTo("Audio Sink"));
		Assert.That((record.L2capPsm, record.RfcommChannel), Is.EqualTo(((ushort?)25, (byte?)null)));

		// Writing it back gives the same bytes, and its size is calculated without writing
		Assert.That(BluetoothServiceRecordSerializer.Instance.SerializeToBytes(record, Endianness.BigEndian), Is.EqualTo(bytes));
		Assert.That(BluetoothServiceRecordSerializer.Instance.CalculateSize(record), Is.EqualTo(bytes.Length));
	}

	[Test]
	public void AServiceReachedOverRfcommGivesItsChannel() {
		var record = BluetoothServiceRecordSerializer.Instance.DeserializeBytes(HandsFreeRecord.ToHexByteArray(), Endianness.BigEndian);
		Assert.That(record.ServiceClasses, Is.EqualTo(new[] { BluetoothUuids.FromShort(0x111E), BluetoothUuids.FromShort(0x1203) }));
		Assert.That((record.L2capPsm, record.RfcommChannel), Is.EqualTo(((ushort?)null, (byte?)1)));
		Assert.That((record.Handle, record.ServiceName), Is.EqualTo(((uint?)null, (string)null)), "A record without them has no handle and no name.");
	}

	[Test]
	public void ALongUuidIsReadInNetworkOrderAndAShortOneStandsForTheBaseUuid() {
		// Audio Sink written out in full is the same UUID as its 16-bit form
		var element = BluetoothSdpElementSerializer.Instance.DeserializeBytes("1C0000110B00001000800000805F9B34FB".ToHexByteArray(), Endianness.BigEndian);
		Assert.That(element.UuidValue, Is.EqualTo(new Guid("0000110b-0000-1000-8000-00805f9b34fb")));
		Assert.That(BluetoothUuids.TryGetShort(element.UuidValue.Value, out var value) ? value : 0, Is.EqualTo(0x110BU));
		Assert.That(BluetoothUuids.TryGetShort(Guid.NewGuid(), out _), Is.False, "A UUID of its own has no short form.");

		// A UUID of its own survives writing and reading
		var uuid = Guid.NewGuid();
		var written = BluetoothSdpElementSerializer.Instance.SerializeToBytes(BluetoothSdpElement.Uuid128(uuid), Endianness.BigEndian);
		Assert.That(BluetoothSdpElementSerializer.Instance.DeserializeBytes(written, Endianness.BigEndian).UuidValue, Is.EqualTo(uuid));
	}

	[TestCase("3505" + "0901", TestName = "DamagedDataIsRefused(a sequence longer than the data)")]
	[TestCase("3502" + "0A00010001", TestName = "DamagedDataIsRefused(an element running beyond its sequence)")]
	[TestCase("48", TestName = "DamagedDataIsRefused(a reserved type)")]
	[TestCase("0B" + "00", TestName = "DamagedDataIsRefused(an integer of eight bytes cut short)")]
	[TestCase("1B" + "0000000000000000", TestName = "DamagedDataIsRefused(a UUID of eight bytes)")]
	[TestCase("3503" + "090001", TestName = "DamagedDataIsRefused(an identifier without a value)")]
	[TestCase("3504" + "0800" + "0800", TestName = "DamagedDataIsRefused(an identifier of one byte)")]
	[TestCase("1903", TestName = "DamagedDataIsRefused(a record that is not a sequence)")]
	public void DamagedDataIsRefused(string hex)
		=> Assert.That(() => BluetoothServiceRecordSerializer.Instance.DeserializeBytes(hex.ToHexByteArray(), Endianness.BigEndian),
			Throws.InstanceOf<InvalidDataException>());

	[Test]
	public void SequencesNestedDeeperThanTheLimitAreRefused() {
		// Each level is a sequence holding the level inside it
		var hex = "3500";
		for (var level = 0; level < BluetoothSdpElementSerializer.MaximumDepth + 5; level++)
			hex = "35" + (hex.Length / 2).ToString("X2") + hex;
		Assert.That(() => BluetoothSdpElementSerializer.Instance.DeserializeBytes(hex.ToHexByteArray(), Endianness.BigEndian), Throws.InstanceOf<InvalidDataException>());
	}
}
