// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;

namespace Sphere10.Framework.Communications;

public class ProtocolMessageEnvelopeSerializer : ItemSerializerBase<ProtocolMessageEnvelope> {
	private readonly IItemSerializer<object> _payloadSerializer;
	private static readonly byte[] MessageEnvelopeMarker = { 0, 1, 2, 3 };
	private static readonly int MessageEnvelopeLength = MessageEnvelopeMarker.Length + sizeof(byte) + sizeof(int) + sizeof(int); // magicID + dispatchType + requestID + messageLength + payload 

	public ProtocolMessageEnvelopeSerializer(IItemSerializer<object> payloadSerializer) {
		_payloadSerializer = payloadSerializer;
	}

	/// <summary>Counts the marker, dispatch type, request ID and payload length that precede the payload, and the payload itself.</summary>
	public override long CalculateSize(SerializationContext context, ProtocolMessageEnvelope item)
		=> MessageEnvelopeLength + _payloadSerializer.CalculateSize(context, item.Message);

	/// <summary>Writes the marker, dispatch type, request ID, the payload length as a 32-bit integer and then the payload.</summary>
	public override void Serialize(ProtocolMessageEnvelope item, EndianBinaryWriter writer, SerializationContext context) {
		// Header, whose payload length is the 32-bit integer the reader takes
		writer.Write(MessageEnvelopeMarker);
		writer.Write((byte)item.DispatchType);
		writer.Write(item.RequestID);
		writer.Write(checked((int)_payloadSerializer.CalculateSize(item.Message)));

		// Payload
		_payloadSerializer.Serialize(item.Message, writer, context);
	}

	public override ProtocolMessageEnvelope Deserialize(EndianBinaryReader reader, SerializationContext context) {
		if (reader.BaseStream.Length < MessageEnvelopeLength)
			throw new ArgumentException("Stream is too short to be a message envelope");

		// Read magic header for message object 
		var magicID = reader.ReadBytes(MessageEnvelopeMarker.Length);
		if (!magicID.AsSpan().SequenceEqual(MessageEnvelopeMarker))
			throw new ArgumentException("Message Magic ID not found, so not a message");

		// Read envelope
		var dispatchType = (ProtocolDispatchType)reader.ReadByte();
		var requestID = reader.ReadInt32();
		var messageLength = reader.ReadInt32();

		if (reader.BaseStream.Length < MessageEnvelopeLength + messageLength)
			throw new ArgumentException("Message payload not found");

		// Deserialize message
		var message = _payloadSerializer.Deserialize(reader, context);

		return new ProtocolMessageEnvelope {
			DispatchType = dispatchType,
			RequestID = requestID,
			Message = message
		};
	}
}

