// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.IO;

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>
/// Serializes a <see cref="KademliaMessage"/> as its header, which is the protocol version, the network, the sender's identifier, the random
/// identifier, the token and the withheld flag, followed by the fields of its type.
/// </summary>
/// <remarks>
/// Messages come from untrusted peers, so every length is checked against the bytes the message has left before anything is allocated. The version
/// is the first byte, and a message of another version is refused there, before any of its other bytes are read as this version would lay them out.
/// </remarks>
public abstract class KademliaMessageSerializerBase<TMessage> : ItemSerializerBase<TMessage>
	where TMessage : KademliaMessage {
	/// <summary>The bytes of the header without its token: the version, the network, the two identifiers, the token's length and the withheld flag.</summary>
	protected static long HeaderSize
		=> PrimitiveSerializer<byte>.Instance.ConstantSize + PrimitiveSerializer<uint>.Instance.ConstantSize + 2 * KademliaIDSerializer.Instance.ConstantSize
			+ PrimitiveSerializer<byte>.Instance.ConstantSize + PrimitiveSerializer<bool>.Instance.ConstantSize;

	/// <summary>The header's size, its token and the size of the message's own fields.</summary>
	public override long CalculateSize(SerializationContext context, TMessage item)
		=> HeaderSize + (item.Token?.Length ?? 0) + CalculateBodySize(context, item);

	/// <summary>Writes the header, then the message's own fields.</summary>
	public override void Serialize(TMessage item, EndianBinaryWriter writer, SerializationContext context) {
		// The header starts with the version and the network, names the sender and the exchange, then carries the token as its length and bytes and
		// the withheld flag
		var token = item.Token ?? [];
		Guard.Argument(token.Length <= KademliaMessage.MaxTokenLength, nameof(item), $"A token carries at most {KademliaMessage.MaxTokenLength} bytes");
		PrimitiveSerializer<byte>.Instance.Serialize(KademliaProtocol.Version, writer, context);
		PrimitiveSerializer<uint>.Instance.Serialize(item.NetworkID, writer, context);
		KademliaIDSerializer.Instance.Serialize(item.SenderID, writer, context);
		KademliaIDSerializer.Instance.Serialize(item.RandomID, writer, context);
		PrimitiveSerializer<byte>.Instance.Serialize((byte)token.Length, writer, context);
		writer.Write(token);
		PrimitiveSerializer<bool>.Instance.Serialize(item.Withheld, writer, context);
		SerializeBody(item, writer, context);
	}

	/// <summary>
	/// Reads the header, refusing another version than <see cref="KademliaProtocol.Version"/> and a token longer than
	/// <see cref="KademliaMessage.MaxTokenLength"/>, then the message's own fields.
	/// </summary>
	/// <exception cref="InvalidDataException">The message is of another version, or its token is too long.</exception>
	public override TMessage Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// Only this version's layout is known, so a message of another version is refused at its first byte
		var version = PrimitiveSerializer<byte>.Instance.Deserialize(reader, context);
		if (version != KademliaProtocol.Version)
			throw new InvalidDataException($"A Kademlia message of version {version} was received, and this node speaks version {KademliaProtocol.Version}");

		// The header precedes the fields, which create the message that the header then completes
		var networkID = PrimitiveSerializer<uint>.Instance.Deserialize(reader, context);
		var senderID = KademliaIDSerializer.Instance.Deserialize(reader, context);
		var randomID = KademliaIDSerializer.Instance.Deserialize(reader, context);
		var tokenLength = PrimitiveSerializer<byte>.Instance.Deserialize(reader, context);
		if (tokenLength > KademliaMessage.MaxTokenLength)
			throw new InvalidDataException($"A token of {tokenLength} bytes is longer than the {KademliaMessage.MaxTokenLength} allowed");
		var token = reader.ReadBytesOrThrow(tokenLength);
		var withheld = PrimitiveSerializer<bool>.Instance.Deserialize(reader, context);
		return DeserializeBody(reader, context) with { NetworkID = networkID, SenderID = senderID, RandomID = randomID, Token = token, Withheld = withheld };
	}

	/// <summary>The size of the message's own fields.</summary>
	protected abstract long CalculateBodySize(SerializationContext context, TMessage item);

	/// <summary>Writes the message's own fields.</summary>
	protected abstract void SerializeBody(TMessage item, EndianBinaryWriter writer, SerializationContext context);

	/// <summary>Reads the message's own fields and creates the message from them, whose header the caller then sets.</summary>
	protected abstract TMessage DeserializeBody(EndianBinaryReader reader, SerializationContext context);
}
