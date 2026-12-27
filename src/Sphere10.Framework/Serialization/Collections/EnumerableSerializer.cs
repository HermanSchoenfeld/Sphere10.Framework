// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

public sealed class EnumerableSerializer<T> : CollectionSerializerBase<IEnumerable<T>, T> {

	public EnumerableSerializer(IItemSerializer<T> itemSerializer, SizeDescriptorStrategy sizeDescriptorStrategy)
		: base(itemSerializer, sizeDescriptorStrategy) {
	}

	/// <summary>
	/// Reads the enumerable back as an array. An array cannot grow in place as the collections of the base class do, so it is built as
	/// <see cref="ArraySerializer{T}"/> builds one, which reserves it in full only when the stream is known to hold the announced count of items.
	/// </summary>
	public override IEnumerable<T> Deserialize(EndianBinaryReader reader, SerializationContext context)
		=> ArraySerializer<T>.DeserializeItems(SizeSerializer, ItemSerializer, ShouldNotifyInstanceActivation, reader, context);

	protected override long GetLength(IEnumerable<T> collection) => collection.LongCount();

	protected override IEnumerable<T> Activate(long capacity) => new T[capacity];

	protected override void SetItem(IEnumerable<T> collection, long index, T item) => ((T[])collection)[index] = item;
}

