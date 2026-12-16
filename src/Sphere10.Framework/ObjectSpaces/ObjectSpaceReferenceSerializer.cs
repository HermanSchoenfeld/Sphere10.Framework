// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

namespace Sphere10.Framework;

/// <summary>
/// Serializer decorator for handling reference types within an ObjectSpace. Wraps a standard
/// <see cref="IItemSerializer{TItem}"/> and creates an <see cref="ObjectSpaceSerializationContext"/>
/// for each sizing, serialization, or deserialization operation so that dimension-typed properties
/// are serialized as lightweight external reference pointers instead of inline objects.
/// </summary>
/// <remarks>
/// When a property's CLR type is registered as a dimension in the ObjectSpace, the underlying
/// <see cref="ReferenceSerializer{TItem}"/> will detect it via the <see cref="ObjectSpaceSerializationContext"/>'s
/// <see cref="SerializationContext.TryClassifyAsExternalReference"/> override and write a lightweight
/// <see cref="ObjectSpaceObjectReference"/> pointer instead of serializing inline.
/// For component objects (types NOT registered as dimensions), serialization falls through to the
/// standard inline behavior. The object the operation was started for is itself a dimension object and
/// is always serialized in full.
/// </remarks>
/// <typeparam name="TItem">The CLR type being serialized (may or may not be a dimension type).</typeparam>
internal sealed class ObjectSpaceReferenceSerializer<TItem> : ItemSerializerDecorator<TItem> {

	private readonly ObjectSpace _objectSpace;

	/// <summary>
	/// Constructs an ObjectSpace-aware reference serializer decorator.
	/// </summary>
	/// <param name="innerSerializer">The inner serializer (typically a <see cref="ReferenceSerializer{TItem}"/> wrapping a CompositeSerializer).</param>
	/// <param name="objectSpace">The ObjectSpace whose dimension this serializer stores. Its contexts classify, write and resolve references through it.</param>
	public ObjectSpaceReferenceSerializer(IItemSerializer<TItem> innerSerializer, ObjectSpace objectSpace)
		: base(innerSerializer) {
		// Every context this serializer creates asks the same ObjectSpace
		Guard.ArgumentNotNull(objectSpace, nameof(objectSpace));
		_objectSpace = objectSpace;
	}

	/// <summary>
	/// Creates an <see cref="ObjectSpaceSerializationContext"/> and delegates to the inner serializer for sizing.
	/// A context the ObjectSpace supplies is used as it is.
	/// </summary>
	public override long CalculateSize(SerializationContext context, TItem item) {
		// The ObjectSpace sizes an object with a context of its own, to read from it what the object references
		if (context is ObjectSpaceSerializationContext)
			return base.CalculateSize(context, item);

		// Any other sizing gets a context of its own, with the item as its root
		using var osContext = new ObjectSpaceSerializationContext(_objectSpace, item, null);
		return base.CalculateSize(osContext, item);
	}

	/// <summary>
	/// Creates an <see cref="ObjectSpaceSerializationContext"/> and delegates to the inner serializer for serialization.
	/// A context the ObjectSpace supplies is used as it is: the ObjectSpace reads from it which dimension objects were written as
	/// pointers when it stores an object, and a comparison context only reads.
	/// </summary>
	public override void Serialize(TItem item, EndianBinaryWriter writer, SerializationContext context) {
		// The ObjectSpace writes with a context of its own when it stores or compares an object
		if (context is ObjectSpaceSerializationContext or ObjectSpaceComparisonContext) {
			base.Serialize(item, writer, context);
			return;
		}

		// Any other write gets a context of its own. The item is its root, so it is written in full and what it references as pointers
		using var osContext = new ObjectSpaceSerializationContext(_objectSpace, item, null);
		base.Serialize(item, writer, osContext);
	}

	/// <summary>
	/// Creates an <see cref="ObjectSpaceSerializationContext"/> and delegates to the inner serializer for deserialization.
	/// A context the ObjectSpace supplies is used as it is, which carries the read it belongs to.
	/// </summary>
	public override TItem Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// The ObjectSpace reads with a context of its own when it loads an object
		if (context is ObjectSpaceSerializationContext)
			return base.Deserialize(reader, context);

		// Any other read is a read of its own. It has no root item, since the object does not exist until the inner serializer creates it
		using var osContext = new ObjectSpaceSerializationContext(_objectSpace, null, new ObjectSpace.ReadOperation());
		return base.Deserialize(reader, osContext);
	}
}
