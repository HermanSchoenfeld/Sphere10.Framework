// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework.Communications.Protocols;

/// <summary>Serializes a <see cref="KademliaPingRequest"/>, which is only the message header.</summary>
public sealed class KademliaPingRequestSerializer : KademliaMessageSerializerBase<KademliaPingRequest> {
	/// <summary>A ping has no fields of its own.</summary>
	protected override long CalculateBodySize(SerializationContext context, KademliaPingRequest item) => 0;

	/// <summary>Writes nothing, as a ping has no fields of its own.</summary>
	protected override void SerializeBody(KademliaPingRequest item, EndianBinaryWriter writer, SerializationContext context) {
		// The header is the whole message
	}

	/// <summary>Creates the ping from its header.</summary>
	protected override KademliaPingRequest DeserializeBody(KademliaID senderID, KademliaID randomID, EndianBinaryReader reader, SerializationContext context)
		=> new() { SenderID = senderID, RandomID = randomID };
}
