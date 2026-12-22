// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaPingResponse"/>, which is only the message header.</summary>
public sealed class KademliaPingResponseSerializer : KademliaMessageSerializerBase<KademliaPingResponse> {
	/// <summary>A ping response has no fields of its own.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaPingResponse item) => 0;

	/// <summary>Writes nothing, as a ping response has no fields of its own.</summary>
	protected override void SerializeBody(KademliaPingResponse item, EndianBinaryWriter writer, SerializationContext context) {
		// The header is the whole message
	}

	/// <summary>Creates the response from its header.</summary>
	protected override KademliaPingResponse DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context)
		=> new() { SenderID = senderID, RandomID = randomID };
}
