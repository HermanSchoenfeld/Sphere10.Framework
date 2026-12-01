// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using NUnit.Framework;
using Sphere10.Framework.Windows.Bluetooth;

namespace Sphere10.Framework.Windows.Tests;

/// <summary>Addresses, classes of device, Windows' times, the names of Windows' Bluetooth registry keys and the pairing answers, without a radio.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
public class BluetoothValueTests {
	[Test]
	public void AnAddressIsReadWithOrWithoutSeparatorsAndWrittenWithColons() {
		var address = BluetoothAddress.Parse("A4:C3:F0:5B:12:9E");
		Assert.That(address.Value, Is.EqualTo(0xA4C3F05B129EUL));
		Assert.That(address.ToString(), Is.EqualTo("A4:C3:F0:5B:12:9E"));
		Assert.That(BluetoothAddress.Parse("a4-c3-f0-5b-12-9e"), Is.EqualTo(address));
		Assert.That(BluetoothAddress.Parse("A4C3F05B129E"), Is.EqualTo(address));
		Assert.That(BluetoothAddress.TryParse("A4:C3:F0", out _), Is.False);
		Assert.That(BluetoothAddress.TryParse("not an address", out _), Is.False);
		Assert.That((new BluetoothAddress(0).IsEmpty, address.IsEmpty), Is.EqualTo((true, false)));
	}

	[Test]
	public void AClassOfDeviceNamesItsKindAndItsServices() {
		// 0x240418 is what a pair of headphones announces: audio/video, headphones, rendering and audio
		var headphones = new BluetoothClassOfDevice(0x240418);
		Assert.That((headphones.MajorClass, headphones.MinorClass), Is.EqualTo((BluetoothMajorDeviceClass.AudioVideo, (byte)6)));
		Assert.That(headphones.ServiceClasses, Is.EqualTo(BluetoothServiceClasses.Rendering | BluetoothServiceClasses.Audio));

		// 0x000540 is a keyboard: a peripheral whose top minor bits say keyboard
		var keyboard = new BluetoothClassOfDevice(0x000540);
		Assert.That((keyboard.MajorClass, keyboard.MinorClass, keyboard.ServiceClasses),
			Is.EqualTo((BluetoothMajorDeviceClass.Peripheral, (byte)0x10, BluetoothServiceClasses.None)));
	}

	[Test]
	public void AWindowsTimeOfZerosIsNoTime() {
		Assert.That(new WinAPI.KERNEL32.SYSTEMTIME().ToDateTime(DateTimeKind.Utc), Is.Null);
		var time = new WinAPI.KERNEL32.SYSTEMTIME { wYear = 2026, wMonth = 11, wDay = 25, wHour = 22, wMinute = 31, wSecond = 4 };
		Assert.That(time.ToDateTime(DateTimeKind.Utc), Is.EqualTo(new DateTime(2026, 11, 25, 22, 31, 4, DateTimeKind.Utc)));
		Assert.That(new WinAPI.KERNEL32.SYSTEMTIME { wYear = 2026, wMonth = 2, wDay = 30 }.ToDateTime(DateTimeKind.Utc), Is.Null,
			"A day the month does not have is no time.");
	}

	[Test]
	public void APortsServiceAndDeviceAreReadFromTheNamesOfItsRegistryKeys() {
		// The service key starts with the class, and an outgoing port's instance ends with the device's address
		Assert.That(Tools.Windows.Bluetooth.TryReadServiceClass("{00001101-0000-1000-8000-00805f9b34fb}_LOCALMFG&0002", out var service), Is.True);
		Assert.That(service, Is.EqualTo(BluetoothUuids.SerialPortService));
		Assert.That(Tools.Windows.Bluetooth.TryReadServiceClass("Dev_98D331F41B22", out _), Is.False);
		Assert.That(Tools.Windows.Bluetooth.ReadInstanceAddress("7&1a2b3c4d&0&98D331F41B22_C00000000"), Is.EqualTo(BluetoothAddress.Parse("98:D3:31:F4:1B:22")));
		Assert.That(Tools.Windows.Bluetooth.ReadInstanceAddress("7&20e1f0f4&0&000000000000_00000000"), Is.Null, "An incoming port names no device.");
	}

	[Test]
	public void APairingAnswerIsLaidOutAsWindowsReadsIt() {
		// The address, the method and the number are little-endian, and an acceptance leaves the negative flag clear
		var device = Device(BluetoothAddress.Parse("B8:F6:53:0E:44:A1"));
		var comparison = new WindowsBluetoothPairingRequest(device, BluetoothPairingMethod.NumericComparison, BluetoothIoCapability.DisplayYesNo, 483920);
		var accepted = Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, comparison, WindowsBluetoothPairingAnswer.Accept());
		Assert.That(accepted.Length, Is.EqualTo(48));
		Assert.That(EndianBitConverter.Little.ToUInt64(accepted), Is.EqualTo(device.Address.Value));
		Assert.That(EndianBitConverter.Little.ToInt32(accepted, 8), Is.EqualTo(3));
		Assert.That(EndianBitConverter.Little.ToUInt32(accepted, 12), Is.EqualTo(483920U));
		Assert.That(accepted[44], Is.Zero);
		Assert.That(Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, comparison, WindowsBluetoothPairingAnswer.Reject())[44], Is.EqualTo(1));

		// A PIN is its bytes and their count; a passkey one number
		var legacy = comparison with { Method = BluetoothPairingMethod.Legacy, Number = null };
		var pin = Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, legacy, WindowsBluetoothPairingAnswer.WithPin("0000"));
		Assert.That((pin[12], pin[13], pin[14], pin[15], pin[16], pin[28]), Is.EqualTo(((byte)'0', (byte)'0', (byte)'0', (byte)'0', (byte)0, (byte)4)));
		var passkey = Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, comparison with { Method = BluetoothPairingMethod.Passkey, Number = null },
			WindowsBluetoothPairingAnswer.WithPasskey(123456));
		Assert.That(EndianBitConverter.Little.ToUInt32(passkey, 12), Is.EqualTo(123456U));

		// An answer without what its method needs is refused
		Assert.That(() => Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, legacy, WindowsBluetoothPairingAnswer.Accept()),
			Throws.InstanceOf<ArgumentException>());
		Assert.That(() => Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, legacy, WindowsBluetoothPairingAnswer.WithPin(new string('1', 17))),
			Throws.InstanceOf<ArgumentException>());
		Assert.That(() => Tools.Windows.Bluetooth.BuildPairingResponse(device.Address, comparison with { Method = BluetoothPairingMethod.Passkey },
			WindowsBluetoothPairingAnswer.WithPasskey(1000000)), Throws.InstanceOf<ArgumentException>());
	}

	[Test]
	public void ANumberIsShownOnlyWhenTheUserHasSomethingToCompareOrType() {
		var device = Device(default);
		var comparison = new WindowsBluetoothPairingRequest(device, BluetoothPairingMethod.NumericComparison, BluetoothIoCapability.DisplayYesNo, 483920);
		Assert.That(comparison.ShowsNumber, Is.True);
		Assert.That(new WindowsBluetoothPairingRequest(device, BluetoothPairingMethod.NumericComparison, BluetoothIoCapability.NoInputNoOutput, 483920).ShowsNumber,
			Is.False, "A headset with no display pairs without a number to compare.");
		Assert.That(new WindowsBluetoothPairingRequest(device, BluetoothPairingMethod.PasskeyNotification, BluetoothIoCapability.KeyboardOnly, 120034).ShowsNumber,
			Is.True);
		Assert.That(new WindowsBluetoothPairingRequest(device, BluetoothPairingMethod.Legacy, BluetoothIoCapability.KeyboardOnly, null).ShowsNumber, Is.False);
	}

	// A speaker with the address, as a search would list it.
	private static WindowsBluetoothDevice Device(BluetoothAddress address)
		=> new(address, "JBL Flip 6", new BluetoothClassOfDevice(0x240414), false, false, false, null, null, default, string.Empty);
}
