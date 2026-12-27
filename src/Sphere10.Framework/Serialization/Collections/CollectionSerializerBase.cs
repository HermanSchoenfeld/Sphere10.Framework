// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

public abstract class CollectionSerializerBase<TCollection, TItem> : ItemSerializerBase<TCollection>, IValueTypeActivatingSerializer where TCollection : IEnumerable {
	private readonly SizeDescriptorSerializer _sizeSerializer;
	private readonly IItemSerializer<TItem> _itemSerializer;

	protected CollectionSerializerBase(IItemSerializer<TItem> itemSerializer, SizeDescriptorStrategy sizeDescriptorStrategy) {
		Guard.ArgumentNotNull(itemSerializer, nameof(itemSerializer));
		_itemSerializer = itemSerializer;
		_sizeSerializer = new SizeDescriptorSerializer(sizeDescriptorStrategy);
		ShouldNotifyInstanceActivation = false;
	}

	/// <summary>
	/// When true, the newly created collection instance is registered with the <see cref="SerializationContext"/>
	/// immediately after activation but before its elements are deserialized. This is required for cyclic graphs
	/// where an element may hold a back-reference to the collection itself. Enabled by <see cref="ReferenceSerializer{TItem}"/>.
	/// </summary>
	public bool ShouldNotifyInstanceActivation { get; set; }

	/// <summary>The bytes that an empty collection takes, which are those of its count.</summary>
	internal override long MinimumSize => _sizeSerializer.MinimumSize;

	/// <summary>The serializer of the count that precedes the items.</summary>
	private protected SizeDescriptorSerializer SizeSerializer => _sizeSerializer;

	/// <summary>The serializer of one item.</summary>
	private protected IItemSerializer<TItem> ItemSerializer => _itemSerializer;

	public override long CalculateSize(SerializationContext context, TCollection collection) {
		var sizeSize = _sizeSerializer.CalculateSize(context, GetLength(collection));
		
		var itemsSize = 0L;
		foreach (var item in collection)
			itemsSize += _itemSerializer.CalculateSize(context, (TItem)item);

		return sizeSize + itemsSize;
	}

	public override void Serialize(TCollection collection, EndianBinaryWriter writer, SerializationContext context) {
		var asArray = collection switch {
			TItem[] arr => arr,
			IEnumerable<TItem> enumerable => enumerable.ToArray(),
			_ => collection.Cast<TItem>().ToArray()
		};
		_sizeSerializer.Serialize(asArray.Length, writer, context);
		foreach (var element in asArray)
			_itemSerializer.Serialize(element, writer, context);
	}

	/// <summary>
	/// Reads a count and that many items into a new collection. The count is trusted only as far as the stream holds that many items: a count that the
	/// bytes left in the stream cannot hold is refused, and a collection whose count nothing vouches for is activated with a first step of capacity and
	/// grows as its items arrive.
	/// </summary>
	/// <exception cref="InvalidDataException">The stream announces a negative count, or one that the bytes left in it cannot hold.</exception>
	public override TCollection Deserialize(EndianBinaryReader reader, SerializationContext context) {
		// The count is whatever the stream announces, so it becomes the capacity only when the stream is known to hold that many items
		var length = _sizeSerializer.DeserializeCount(reader, context, _itemSerializer.MinimumSize, out var reservable);
		var collection = Activate(reservable);
		if (ShouldNotifyInstanceActivation)
			context.SetDeserializingItem(collection);  // needed for cyclic references (items may reference collection)
		for (var i = 0L; i < length; i++) {
			var item = _itemSerializer.Deserialize(reader, context);
			SetItem(collection, i, item);
		}
		OnItemsSet(collection);
		return collection;
	}

	protected abstract long GetLength(TCollection collection);

	/// <summary>
	/// Creates the collection that the items are set into. The capacity is a hint and may be below the count of the items that follow, because a count
	/// that the stream cannot vouch for is reserved only in a first step.
	/// </summary>
	protected abstract TCollection Activate(long capacity);
	
	protected abstract void SetItem(TCollection collection, long index, TItem item);

	/// <summary>
	/// Called once after the last item has been set. Items are written in the collection's enumeration order, so a collection
	/// that enumerates in a different order to the one it is filled in (such as a stack) restores its order here.
	/// </summary>
	protected virtual void OnItemsSet(TCollection collection) {
	}
}

