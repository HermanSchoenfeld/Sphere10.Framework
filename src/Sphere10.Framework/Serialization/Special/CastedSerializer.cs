// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework;

/// <summary>
/// A serializer that re-interprets the arguments of another serializer arguments (useful for casting)
/// </summary>
public class CastedSerializer<TFrom, TTo> : IItemSerializer<TTo>  {
	private readonly IItemSerializer<TFrom> _serializer;

	public CastedSerializer(IItemSerializer<TFrom> innerSerializer) {
		_serializer = innerSerializer;
	}

	Type IItemSizer.ItemType => typeof(TFrom);	// NOTE: Only casts TItem -> TBase, doesn't serialize all instances of TBase

	public bool SupportsNull => _serializer.SupportsNull;

	public bool IsConstantSize => _serializer.IsConstantSize;

	public long ConstantSize => _serializer.ConstantSize;

	/// <summary>The fewest bytes that any item takes, which the inner serializer tells because it writes every byte of a cast item.</summary>
	long IItemSizer.MinimumSize => _serializer.MinimumSize;

	public long CalculateTotalSize(SerializationContext context, IEnumerable<TTo> items, bool calculateIndividualItems, out long[] itemSizes) 
		=> _serializer.CalculateTotalSize(context, items.Cast<TFrom>(), calculateIndividualItems, out itemSizes);

	public long CalculateSize(SerializationContext context, TTo item) 
		=> _serializer.CalculateSize(context, (TFrom)(object)item);

	public void Serialize(TTo item, EndianBinaryWriter writer, SerializationContext context) 
		=> _serializer.Serialize((TFrom)(object)item, writer, context);

	public TTo Deserialize(EndianBinaryReader reader, SerializationContext context) 
		=> (TTo)_serializer.PackedDeserialize(reader, context);
}

