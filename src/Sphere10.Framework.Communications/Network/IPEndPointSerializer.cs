// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;
using System.Net;
using System.Net.Sockets;

namespace Sphere10.Framework.Communications;

/// <summary>
/// Serializes an <see cref="IPEndPoint"/> as the length of its address, the address bytes in network order and the port in the writer's byte
/// order, so IPv4 and IPv6 endpoints share one format.
/// </summary>
/// <remarks>The address length is 4 for IPv4 and 16 for IPv6, and any other length is refused on reading. The IPv6 scope ID is not kept.</remarks>
public sealed class IPEndPointSerializer : ItemSerializerBase<IPEndPoint> {
	/// <summary>The shared instance, which keeps no state.</summary>
	public static IPEndPointSerializer Instance { get; } = new();

	/// <summary>One length byte, the 4 or 16 address bytes and the two port bytes.</summary>
	public override long CalculateSize(SerializationContext context, IPEndPoint item)
		=> sizeof(byte) + (item.AddressFamily == AddressFamily.InterNetworkV6 ? 16 : 4) + sizeof(ushort);

	/// <summary>Writes the address length, the address and the port.</summary>
	public override void Serialize(IPEndPoint item, EndianBinaryWriter writer, SerializationContext context) {
		// The address length tells IPv4 from IPv6
		var address = item.Address.GetAddressBytes();
		writer.Write((byte)address.Length);
		writer.Write(address);
		writer.Write((ushort)item.Port);
	}

	/// <summary>Reads an endpoint, refusing an address that is neither 4 nor 16 bytes long.</summary>
	public override IPEndPoint Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// Only IPv4 and IPv6 address lengths are accepted
		var addressLength = reader.ReadByte();
		if (addressLength is not (4 or 16))
			throw new InvalidDataException($"An IP address is 4 or 16 bytes long, not {addressLength}");
		var address = reader.ReadBytesOrThrow(addressLength);
		return new IPEndPoint(new IPAddress(address), reader.ReadUInt16());
	}
}
