// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Linq;

namespace Sphere10.Framework.Windows.Bluetooth;

/// <summary>
/// One service record a device publishes through SDP: its attributes in the order the device sent them. The properties read the
/// attributes every record has (Bluetooth Core, Vol 3, Part B, 5.1); <see cref="BluetoothServiceRecordSerializer"/> reads and writes it.
/// </summary>
/// <param name="Attributes">The record's attributes.</param>
public sealed record BluetoothServiceRecord(BluetoothSdpAttribute[] Attributes) {
	/// <summary>The record's handle on the device.</summary>
	public const ushort ServiceRecordHandleId = 0x0000;

	/// <summary>The service classes the record belongs to, the most specific first.</summary>
	public const ushort ServiceClassIdListId = 0x0001;

	/// <summary>The protocol stacks that reach the service, each a protocol UUID with its parameters.</summary>
	public const ushort ProtocolDescriptorListId = 0x0004;

	/// <summary>The languages the record's text is in, each with the attribute number its text starts at.</summary>
	public const ushort LanguageBaseAttributeIdListId = 0x0006;

	/// <summary>The profiles the service follows, each with its version.</summary>
	public const ushort BluetoothProfileDescriptorListId = 0x0009;

	/// <summary>Where the text of the primary language starts when the record does not say.</summary>
	public const ushort PrimaryLanguageBaseId = 0x0100;

	/// <summary>The service's name, counted from a language's base.</summary>
	public const ushort ServiceNameOffset = 0x0000;

	/// <summary>The record's handle, or null when the record has none.</summary>
	public uint? Handle => (uint?)Find(ServiceRecordHandleId)?.UnsignedValue;

	/// <summary>The service classes the record belongs to, the most specific first.</summary>
	public Guid[] ServiceClasses
		=> Find(ServiceClassIdListId)?.Elements.Select(element => element.UuidValue).Where(uuid => uuid.HasValue).Select(uuid => uuid.Value).ToArray()
			?? Array.Empty<Guid>();

	/// <summary>The service's name in the record's first language, or null when it has none.</summary>
	public string ServiceName {
		get {
			// The first language's base says where its text starts; a record without the list uses the primary base.
			var languages = Find(LanguageBaseAttributeIdListId)?.Elements;
			var languageBase = languages is { Length: >= 3 } && languages[2].UnsignedValue is { } declared ? (ushort)declared : PrimaryLanguageBaseId;
			return Find((ushort)(languageBase + ServiceNameOffset))?.TextValue;
		}
	}

	/// <summary>The L2CAP PSM of the record's first protocol stack, or null when it gives none.</summary>
	public ushort? L2capPsm => (ushort?)ProtocolParameter(BluetoothUuids.L2capProtocol);

	/// <summary>The RFCOMM channel of the record's first protocol stack, or null when the service is not reached over RFCOMM.</summary>
	public byte? RfcommChannel => (byte?)ProtocolParameter(BluetoothUuids.RfcommProtocol);

	/// <summary>The value of an attribute, or null when the record does not have it.</summary>
	public BluetoothSdpElement Find(ushort id) => Attributes.FirstOrDefault(attribute => attribute.Id == id)?.Value;

	// The first parameter of a protocol in the first protocol stack, such as the PSM after L2CAP or the channel after RFCOMM.
	private ulong? ProtocolParameter(Guid protocol) {
		// The list is a sequence of protocol descriptors, or an alternative of such sequences of which the first is taken.
		var list = Find(ProtocolDescriptorListId);
		if (list?.Type == BluetoothSdpElementType.Alternative)
			list = list.Elements.FirstOrDefault();
		var descriptor = list?.Elements.FirstOrDefault(element => element.Elements.FirstOrDefault()?.UuidValue == protocol);
		return descriptor?.Elements.Skip(1).FirstOrDefault()?.UnsignedValue;
	}
}
