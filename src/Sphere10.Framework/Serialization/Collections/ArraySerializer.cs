// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.IO;

namespace Sphere10.Framework;

/// <summary>
/// Serializes an array as its count followed by its items. Reading trusts the count only as far as the stream holds that many items: a count that the
/// bytes left in the stream cannot hold is refused, and an array whose count nothing vouches for grows as its items arrive.
/// </summary>
public class ArraySerializer<T> : ItemSerializerBase<T[]>, IValueTypeActivatingSerializer {
	private readonly SizeDescriptorSerializer _sizeSerializer;
	private readonly IItemSerializer<T> _valueSerializer;

	public ArraySerializer(IItemSerializer<T> valueSerializer, SizeDescriptorStrategy sizeDescriptorStrategy = SizeDescriptorStrategy.UseCVarInt) {
		Guard.ArgumentNotNull(valueSerializer, nameof(valueSerializer));
		_valueSerializer = valueSerializer; // support null values
		_sizeSerializer = new SizeDescriptorSerializer(sizeDescriptorStrategy);
	}

	/// <summary>
	/// When true, the newly allocated array is registered with the <see cref="SerializationContext"/> before its
	/// elements are deserialized, allowing cyclic back-references from elements to the array itself.
	/// Enabled by <see cref="ReferenceSerializer{TItem}"/>; defaults to false.
	/// </summary>
	public bool ShouldNotifyInstanceActivation { get; set; }

	/// <summary>The bytes that an empty array takes, which are those of its count.</summary>
	internal override long MinimumSize => _sizeSerializer.MinimumSize;

	public override long CalculateSize(SerializationContext context, T[] item)
		=> _sizeSerializer.CalculateSize(context, item.Length) + _valueSerializer.CalculateTotalSize(context, item, false, out _);

	public override void Serialize(T[] item, EndianBinaryWriter writer, SerializationContext context) {
		_sizeSerializer.Serialize(item.Length, writer, context);
		foreach (var element in item)
			_valueSerializer.Serialize(element, writer, context);
	}

	/// <inheritdoc />
	/// <exception cref="InvalidDataException">The stream announces a count that no array can have, or that the bytes left in it cannot hold.</exception>
	public override T[] Deserialize(EndianBinaryReader reader, SerializationContext context)
		=> DeserializeItems(_sizeSerializer, _valueSerializer, ShouldNotifyInstanceActivation, reader, context);

	/// <summary>
	/// Reads a count and that many items into an array, without trusting the count beyond what the stream holds. An array that
	/// <paramref name="notifyActivation"/> registers with the context exists in full before its first item is read, since its items may refer back to
	/// it. Such an array is reserved as announced even when nothing vouches for its count, which is the one case this method cannot bound.
	/// </summary>
	internal static T[] DeserializeItems(SizeDescriptorSerializer sizeSerializer, IItemSerializer<T> itemSerializer, bool notifyActivation, EndianBinaryReader reader,
	                                     SerializationContext context) {
		// The count is whatever the stream announces, so the array is reserved in full only when the stream is known to hold that many items
		var count = sizeSerializer.DeserializeCount(reader, context, itemSerializer.MinimumSize, out var reservable);
		if (count > Array.MaxLength)
			throw new InvalidDataException($"The stream announces an array of {count} items, which no array can hold");
		var array = new T[notifyActivation ? count : reservable];
		if (notifyActivation)
			context.SetDeserializingItem(array); // needed for cyclic references (items may reference collection)

		// An array that was not reserved in full doubles as its items arrive, and ends at exactly the count
		for (var i = 0; i < count; i++) {
			if (i == array.Length)
				Array.Resize(ref array, (int)Math.Min(count, array.Length * 2L));
			array[i] = itemSerializer.Deserialize(reader, context);
		}
		return array;
	}
}
