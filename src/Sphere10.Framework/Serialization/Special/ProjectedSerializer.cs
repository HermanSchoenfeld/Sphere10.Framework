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

public class ProjectedSerializer<TFrom, TTo> : IItemSerializer<TTo> {
	private readonly IItemSerializer<TFrom> _sourceSerializer;
	private readonly Func<TFrom, TTo> _projection;
	private readonly Func<TTo, TFrom> _inverseProjection;

	public ProjectedSerializer(IItemSerializer<TFrom> sourceSerializer, Func<TFrom, TTo> projection, Func<TTo, TFrom> inverseProjection) {
		_sourceSerializer = sourceSerializer;
		_projection = projection;
		_inverseProjection = inverseProjection;
	}
	
	public bool SupportsNull => _sourceSerializer.SupportsNull;

	public bool IsConstantSize => _sourceSerializer.IsConstantSize;

	public long ConstantSize => _sourceSerializer.ConstantSize;

	/// <summary>The fewest bytes that any item takes, which the source serializer tells because it writes every byte of a projected item.</summary>
	long IItemSizer.MinimumSize => _sourceSerializer.MinimumSize;

	public long CalculateTotalSize(SerializationContext context, IEnumerable<TTo> items, bool calculateIndividualItems, out long[] itemSizes) 
		=> _sourceSerializer.CalculateTotalSize(context, items.Select(_inverseProjection), calculateIndividualItems, out itemSizes);

	public long CalculateSize(SerializationContext context, TTo item) 
		=> _sourceSerializer.CalculateSize(context, _inverseProjection(item));

	public void Serialize(TTo item, EndianBinaryWriter writer, SerializationContext context) 
		=> _sourceSerializer.Serialize(_inverseProjection(item), writer, context);

	public TTo Deserialize(EndianBinaryReader reader, SerializationContext context) 
		=> _projection(_sourceSerializer.Deserialize(reader, context));

}

