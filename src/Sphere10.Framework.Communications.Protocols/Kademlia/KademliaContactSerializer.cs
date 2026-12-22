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

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaContact"/> as its identifier followed by its endpoint.</summary>
public sealed class KademliaContactSerializer : ItemSerializerBase<KademliaContact> {
	/// <summary>The fewest bytes a contact takes, which is that of a contact with an IPv4 endpoint.</summary>
	public const int MinimumSize = KademliaID.ByteLength + 1 + 4 + 2;

	/// <summary>The shared instance, which keeps no state.</summary>
	public static KademliaContactSerializer Instance { get; } = new();

	/// <summary>The identifier's 20 bytes and the endpoint's size.</summary>
	public override long CalculateSize(SerializationContext context, KademliaContact item)
		=> KademliaID.ByteLength + IPEndPointSerializer.Instance.CalculateSize(context, item.Endpoint);

	/// <summary>Writes the identifier, then the endpoint.</summary>
	public override void Serialize(KademliaContact item, EndianBinaryWriter writer, SerializationContext context) {
		// The identifier precedes the endpoint
		KademliaIDSerializer.Instance.Serialize(item.ID, writer, context);
		IPEndPointSerializer.Instance.Serialize(item.Endpoint, writer, context);
	}

	/// <summary>
	/// Reads the identifier, then the endpoint, and throws an <see cref="InvalidDataException"/> for an endpoint that names no single node, which is
	/// port 0, an unspecified address, the IPv4 broadcast address or a multicast address.
	/// </summary>
	public override KademliaContact Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// A peer cannot send this node to a group of hosts or to nowhere
		var id = KademliaIDSerializer.Instance.Deserialize(reader, context);
		var endpoint = IPEndPointSerializer.Instance.Deserialize(reader, context);
		var address = endpoint.Address;
		var isIPv4Multicast = address.AddressFamily == AddressFamily.InterNetwork && (address.GetAddressBytes()[0] & 0xF0) == 0xE0;
		if (endpoint.Port == 0 || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.Broadcast)
			|| address.IsIPv6Multicast || isIPv4Multicast)
			throw new InvalidDataException($"A contact cannot be reached at {endpoint}");
		return new KademliaContact(id, endpoint);
	}
}
